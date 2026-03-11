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
    public class OutboundService : IOutboundService
    {
        private readonly IOutboundOrderRepository _repo;
        private readonly IInventoryRepository _invRepo;
        private readonly WmsDbContext _db;

        public OutboundService(IOutboundOrderRepository repo,
            IInventoryRepository invRepo, WmsDbContext db)
        { _repo = repo; _invRepo = invRepo; _db = db; }

        public async Task<PickListResponseDto> CreateOrderAndGeneratePickListAsync(
            OutboundOrderCreateDto dto, string createdBy)
        {
            if (dto.Lines == null || dto.Lines.Count == 0)
                throw new InvalidOperationException("Outbound order must contain at least one line");

            var orderNo = await _repo.GenerateOrderNoAsync();
            var order = new OutboundOrder
            {
                TenantID = dto.TenantID,
                OrderNo = orderNo,
                CustomerName = dto.CustomerName,
                DeliveryAddress = dto.DeliveryAddress,
                ScheduledDate = dto.ScheduledDate,
                Notes = dto.Notes,
                CreatedBy = createdBy,
                Status = "Pick List Generated"
            };

            var pickItems = new List<PickListItemDto>();
            int seq = 1;

            foreach (var line in dto.Lines)
            {
                if (line.RequestedQty <= 0) continue;

                int remaining = line.RequestedQty;
                var batches = await _invRepo.GetFIFOBatchesAsync(line.ItemID, dto.TenantID);

                var orderLine = new OutboundOrderLine
                {
                    ItemID = line.ItemID,
                    RequestedQty = line.RequestedQty,
                    Status = "Pending"
                };

                foreach (var batch in batches)
                {
                    if (remaining <= 0) break;

                    var available = batch.Quantity - batch.ReservedQty;
                    if (available <= 0) continue;

                    var loc = batch.Location
                        ?? throw new InvalidOperationException($"Inventory {batch.InventoryID} has no location");
                    var zoneName = loc.Zone?.ZoneName ?? "N/A";
                    var itemName = batch.Item?.ItemName ?? $"Item#{line.ItemID}";
                    var itemSku = batch.Item?.SKU;

                    int qty = Math.Min(remaining, available);

                    batch.ReservedQty += qty;
                    remaining -= qty;

                    orderLine.PickLocationID = batch.LocationID;
                    orderLine.BatchNo = batch.BatchNo;

                    pickItems.Add(new PickListItemDto(
                        0, seq++, itemName, itemSku,
                        loc.LocationCode, zoneName,
                        loc.AisleNo, loc.RackNo, loc.TakNo, batch.BatchNo,
                        batch.ExpiryDate?.ToString("dd MMM yyyy"),
                        qty
                    ));
                }

                if (remaining > 0) orderLine.Status = "Short";
                order.Lines.Add(orderLine);
            }

            var tenant = await _db.Tenants.FindAsync(dto.TenantID);
            order.OutboundCharge = order.Lines.Count * (tenant?.OutboundRate ?? 0);

            await _repo.AddAsync(order);
            await _db.SaveChangesAsync();

            return new PickListResponseDto(
                order.OutboundOrderID, order.OrderNo, order.CustomerName,
                pickItems.OrderBy(p => p.LocationCode).ToList(),
                order.OutboundCharge);
        }

        public async Task<PickListResponseDto?> GetPickListAsync(int orderId)
        {
            var order = await _repo.GetWithLinesAsync(orderId);
            if (order == null) return null;

            var pickItems = new List<PickListItemDto>();
            int seq = 1;
            foreach (var line in order.Lines)
            {
                if (line.PickLocation == null) continue;
                var loc = line.PickLocation;
                pickItems.Add(new PickListItemDto(
                    line.LineID, seq++, line.Item!.ItemName, line.Item.SKU,
                    loc.LocationCode, loc.Zone!.ZoneName,
                    loc.AisleNo, loc.RackNo, loc.TakNo, line.BatchNo, null,
                    line.RequestedQty - line.PickedQty
                ));
            }
            return new PickListResponseDto(
                order.OutboundOrderID, order.OrderNo, order.CustomerName,
                pickItems.OrderBy(p => p.LocationCode).ToList(),
                order.OutboundCharge);
        }

        public async Task<string> ConfirmPickingAsync(int orderId)
        {
            var order = await _repo.GetWithLinesAsync(orderId)
                ?? throw new KeyNotFoundException("Order not found");

            foreach (var line in order.Lines.Where(l => l.Status != "Short"))
            {
                var inv = await _invRepo.FindExactAsync(
                    order.TenantID, line.ItemID,
                    line.PickLocationID ?? 0, line.BatchNo);

                if (inv != null)
                {
                    line.PickedQty = line.RequestedQty;
                    inv.Quantity -= line.PickedQty;
                    inv.ReservedQty -= line.PickedQty;
                    inv.LastUpdated = DateTime.UtcNow;

                    // Free location if empty
                    if (inv.Quantity <= 0)
                    {
                        bool otherStock = await _db.Inventories.AnyAsync(i =>
                            i.LocationID == line.PickLocationID && i.Quantity > 0 &&
                            i.InventoryID != inv.InventoryID);
                        if (!otherStock)
                        {
                            var loc = await _db.Locations.FindAsync(line.PickLocationID);
                            if (loc != null)
                            {
                                loc.IsOccupied = false;
                                loc.CurrentTenantID = null;
                                var log = await _db.RentalLogs
                                    .Where(r => r.LocationID == loc.LocationID && r.EndDate == null)
                                    .OrderByDescending(r => r.StartDate)
                                    .FirstOrDefaultAsync();
                                if (log != null) log.EndDate = DateTime.UtcNow;
                            }
                        }
                    }
                }

                _db.StockTransactions.Add(new StockTransaction
                {
                    TenantID = order.TenantID,
                    ItemID = line.ItemID,
                    LocationID = line.PickLocationID ?? 0,
                    Type = "OUT",
                    Quantity = line.PickedQty,
                    BatchNo = line.BatchNo,
                    ReferenceNo = order.OrderNo,
                    OutboundOrderID = orderId
                });
                line.Status = "Picked";
            }

            order.Status = "Dispatched";
            order.DispatchedDate = DateTime.UtcNow;
            await _db.SaveChangesAsync();
            return order.OrderNo;
        }
    }
}
