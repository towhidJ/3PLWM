using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Warehouse.Application.DTOs;
using Warehouse.Application.Interface;
using Warehouse.Application.IService;
using Warehouse.Domain.Entities;
using Warehouse.Infrastructure.Data;

namespace Warehouse.Infrastructure.Service
{
    public class InboundService : IInboundService
    {
        private readonly IInboundOrderRepository _repo;
        private readonly IInventoryRepository _invRepo;
        private readonly ILocationRepository _locRepo;
        private readonly WmsDbContext _db;

        public InboundService(IInboundOrderRepository repo, IInventoryRepository invRepo,
            ILocationRepository locRepo, WmsDbContext db)
        { _repo = repo; _invRepo = invRepo; _locRepo = locRepo; _db = db; }

        public async Task<InboundOrderResponseDto> CreateOrderAsync(InboundOrderCreateDto dto, string createdBy)
        {
            var orderNo = await _repo.GenerateOrderNoAsync();
            var order = new InboundOrder
            {
                TenantID = dto.TenantID,
                OrderNo = orderNo,
                SupplierName = dto.SupplierName,
                ExpectedDate = dto.ExpectedDate,
                TruckNo = dto.TruckNo,
                GatePassNo = dto.GatePassNo,
                Notes = dto.Notes,
                CreatedBy = createdBy,
                TotalItems = dto.Lines.Sum(l => l.ExpectedQty)
            };

            foreach (var line in dto.Lines)
            {
                // Auto-suggest location
                var suggestions = await GetSuggestionsAsync(line.ItemID, dto.TenantID);
                order.Lines.Add(new InboundOrderLine
                {
                    ItemID = line.ItemID,
                    ExpectedQty = line.ExpectedQty,
                    BatchNo = line.BatchNo,
                    ExpiryDate = line.ExpiryDate,
                    SuggestedLocationID = suggestions.FirstOrDefault()?.LocationID
                });
            }

            await _repo.AddAsync(order);
            await _repo.SaveChangesAsync();
            return await MapOrderAsync(order.InboundOrderID);
        }

        public async Task<InboundOrderResponseDto?> GetOrderAsync(int id)
        {
            var o = await _repo.GetWithLinesAsync(id);
            return o == null ? null : await MapOrderAsync(id);
        }

        public async Task<int?> GetOrderTenantIdAsync(int orderId)
            => (await _repo.GetByIdAsync(orderId))?.TenantID;

        public async Task<PagedResult<InboundOrderResponseDto>> GetByTenantAsync(int tenantID, QueryParams q, string? status = null)
        {
            var orders = await _repo.GetByTenantAsync(tenantID, status);
            var total = orders.Count;
            var paged = orders.Skip((q.Page - 1) * q.PageSize).Take(q.PageSize).ToList();
            var dtos = new List<InboundOrderResponseDto>();
            foreach (var o in paged) dtos.Add(await MapOrderAsync(o.InboundOrderID));
            return new PagedResult<InboundOrderResponseDto>(dtos, total, q.Page, q.PageSize,
                (int)Math.Ceiling(total / (double)q.PageSize));
        }

        public async Task<InboundOrderResponseDto> ProcessScanAsync(int orderId, InboundScanDto dto)
        {
            var order = await _repo.GetWithLinesAsync(orderId)
                ?? throw new KeyNotFoundException("Order not found");
            var line = order.Lines.FirstOrDefault(l => l.LineID == dto.LineID)
                ?? throw new KeyNotFoundException("Order line not found");

            var targetLocationId = dto.ActualLocationID > 0
                ? dto.ActualLocationID
                : (line.SuggestedLocationID ?? 0);

            if (targetLocationId <= 0)
                throw new InvalidOperationException("No valid location selected for put-away");

            var loc = await _locRepo.GetByIdAsync(targetLocationId)
                ?? throw new KeyNotFoundException("Location not found");

            if (!loc.IsActive)
                throw new InvalidOperationException("Location is inactive");

            if (loc.CurrentTenantID.HasValue && loc.CurrentTenantID != order.TenantID)
                throw new InvalidOperationException("Location is already assigned to another tenant");

            line.ReceivedQty += dto.ScannedQty;
            line.ActualLocationID = targetLocationId;
            line.BatchNo = dto.BatchNo;
            line.ExpiryDate = dto.ExpiryDate.HasValue
                ? DateOnly.FromDateTime(dto.ExpiryDate.Value) : null;
            line.QCStatus = dto.QCStatus ?? "Pass";

            var inv = await _invRepo.FindExactAsync(order.TenantID, line.ItemID,
                targetLocationId, dto.BatchNo);
            if (inv != null)
            {
                inv.Quantity += dto.ScannedQty;
                inv.LastUpdated = DateTime.UtcNow;
            }
            else
            {
                await _invRepo.AddAsync(new Inventory
                {
                    TenantID = order.TenantID,
                    ItemID = line.ItemID,
                    LocationID = targetLocationId,
                    BatchNo = dto.BatchNo,
                    ExpiryDate = dto.ExpiryDate.HasValue
                        ? DateOnly.FromDateTime(dto.ExpiryDate.Value) : null,
                    Quantity = dto.ScannedQty
                });
            }

            loc.IsOccupied = true;
            loc.CurrentTenantID = order.TenantID;
            loc.AllocationDate = DateTime.UtcNow;

            _db.StockTransactions.Add(new StockTransaction
            {
                TenantID = order.TenantID,
                ItemID = line.ItemID,
                LocationID = targetLocationId,
                Type = "IN",
                Quantity = dto.ScannedQty,
                BatchNo = dto.BatchNo,
                ExpiryDate = dto.ExpiryDate.HasValue
                    ? DateOnly.FromDateTime(dto.ExpiryDate.Value) : null,
                ReferenceNo = order.OrderNo,
                InboundOrderID = orderId
            });

            var tenant = await _db.Tenants.FindAsync(order.TenantID);
            _db.RentalLogs.Add(new RentalLog
            {
                TenantID = order.TenantID,
                LocationID = targetLocationId,
                DailyRateAtTime = tenant?.DailyTakRate ?? 0
            });

            bool allReceived = order.Lines.All(l => l.ReceivedQty >= l.ExpectedQty);
            if (allReceived)
            {
                order.Status = "Completed";
                order.ReceivedDate = DateTime.UtcNow;
            }
            else order.Status = "Receiving";

            await _repo.SaveChangesAsync();
            return await MapOrderAsync(orderId);
        }

        public async Task<InboundOrderResponseDto> CompleteOrderAsync(int orderId)
        {
            var order = await _repo.GetByIdAsync(orderId)
                ?? throw new KeyNotFoundException("Order not found");

            order.Status = "Completed";
            order.ReceivedDate = DateTime.UtcNow;
            order.InboundCharge = (await _db.Tenants.FindAsync(order.TenantID))?.InboundRate ?? 0;

            await _repo.SaveChangesAsync();
            return await MapOrderAsync(orderId);
        }

        public async Task<List<LocationSuggestionDto>> GetSuggestionsAsync(int itemID, int tenantID)
        {
            var suggestions = new List<LocationSuggestionDto>();
            var item = await _db.Items.Include(i => i.Category)
                .FirstOrDefaultAsync(i => i.ItemID == itemID);

            // Rule 1: Consolidate with existing stock
            var existingLocs = await _db.Inventories
                .Include(i => i.Location).ThenInclude(l => l!.Zone)
                .Where(i => i.TenantID == tenantID && i.ItemID == itemID && i.Quantity > 0)
                .ToListAsync();

            suggestions.AddRange(existingLocs.Select(i => new LocationSuggestionDto(
                i.LocationID, i.Location!.LocationCode,
                i.Location.Zone!.ZoneName, i.Location.TotalSqFt,
                $"Consolidate — {i.Quantity} units already here", true)));

            // Rule 2: Category-based preferred zone
            string preferredZone = item?.Category?.CategoryName switch
            {
                "FMCG" or "Food & Beverage" => "ZA",
                "Pharmaceutical" => "ZC",
                "Raw Materials" => "ZB",
                _ => "ZA"
            };

            var emptyInZone = await _locRepo.GetEmptyLocationsAsync(preferredZone);
            suggestions.AddRange(emptyInZone.Take(3).Select(l => new LocationSuggestionDto(
                l.LocationID, l.LocationCode, l.Zone!.ZoneName, l.TotalSqFt,
                $"Empty — preferred zone ({preferredZone})", false)));

            // Rule 3: Fallback
            if (suggestions.Count == 0)
            {
                var any = await _locRepo.GetEmptyLocationsAsync();
                suggestions.AddRange(any.Take(3).Select(l => new LocationSuggestionDto(
                    l.LocationID, l.LocationCode, l.Zone!.ZoneName, l.TotalSqFt,
                    "Available location", false)));
            }

            return suggestions.DistinctBy(s => s.LocationID).Take(5).ToList();
        }

        private async Task<InboundOrderResponseDto> MapOrderAsync(int id)
        {
            var o = await _repo.GetWithLinesAsync(id);
            return new InboundOrderResponseDto(
                o!.InboundOrderID, o.OrderNo, o.SupplierName,
                o.ExpectedDate?.ToString("dd MMM yyyy"),
                o.ReceivedDate?.ToString("dd MMM yyyy HH:mm"),
                o.Status, o.TotalItems, o.InboundCharge, o.CreatedAt,
                o.Lines.Select(l => new InboundLineResponseDto(
                    l.LineID, l.Item?.ItemName ?? "", l.Item?.SKU,
                    l.ExpectedQty, l.ReceivedQty,
                    l.SuggestedLocation?.LocationCode,
                    l.ActualLocation?.LocationCode, l.QCStatus
                )).ToList()
            );
        }
    }
}
