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
    public class InventoryService : IInventoryService
    {
        private readonly IInventoryRepository _repo;
        private readonly WmsDbContext _db;

        public InventoryService(IInventoryRepository repo, WmsDbContext db)
        { _repo = repo; _db = db; }

        public async Task<PagedResult<InventoryResponseDto>> GetByTenantAsync(int tenantID, QueryParams q)
        {
            var inv = await _repo.GetByTenantAsync(tenantID);
            if (!string.IsNullOrEmpty(q.Search))
                inv = inv.Where(i =>
                    (i.Item?.ItemName ?? "").Contains(q.Search, StringComparison.OrdinalIgnoreCase) ||
                    (i.Item?.SKU ?? "").Contains(q.Search, StringComparison.OrdinalIgnoreCase))
                    .ToList();

            var total = inv.Count;
            var paged = inv.Skip((q.Page - 1) * q.PageSize).Take(q.PageSize).ToList();
            return new PagedResult<InventoryResponseDto>(
                paged.Select(MapDto).ToList(), total, q.Page, q.PageSize,
                (int)Math.Ceiling(total / (double)q.PageSize));
        }

        public async Task<List<InventoryResponseDto>> GetByItemAsync(int itemID, int tenantID)
        {
            var inv = await _repo.GetByItemAsync(itemID, tenantID);
            return inv.Select(MapDto).ToList();
        }

        public async Task<List<ExpiryAlertDto>> GetExpiryAlertsAsync(int daysAhead)
        {
            var alerts = await _repo.GetExpiryAlertsAsync(daysAhead);
            return alerts.Select(a => new ExpiryAlertDto(
                a.Item!.ItemName, a.Item.SKU, a.BatchNo,
                a.Tenant!.TenantName,
                a.ExpiryDate!.Value.ToString("dd MMM yyyy"),
                (a.ExpiryDate!.Value.ToDateTime(TimeOnly.MinValue) - DateTime.UtcNow).Days,
                a.Quantity, a.Location!.LocationCode
            )).ToList();
        }

        public async Task AdjustStockAsync(StockAdjustDto dto, string username)
        {
            var inv = await _db.Inventories
                .FirstOrDefaultAsync(i => i.ItemID == dto.ItemID &&
                                          i.LocationID == dto.LocationID);
            if (inv == null)
                throw new KeyNotFoundException("Inventory record not found");

            int diff = dto.Quantity - inv.Quantity;
            inv.Quantity = dto.Quantity;
            inv.LastUpdated = DateTime.UtcNow;

            _db.StockTransactions.Add(new StockTransaction
            {
                TenantID = inv.TenantID,
                ItemID = dto.ItemID,
                LocationID = dto.LocationID,
                Type = diff >= 0 ? "IN" : "OUT",
                Quantity = Math.Abs(diff),
                Notes = $"Manual adjustment: {dto.Reason}",
                CreatedBy = username
            });
            await _db.SaveChangesAsync();
        }

        private static InventoryResponseDto MapDto(Inventory i)
        {
            string health = "OK";
            if (i.ExpiryDate.HasValue)
            {
                int days = (i.ExpiryDate.Value.ToDateTime(TimeOnly.MinValue) - DateTime.UtcNow).Days;
                health = days <= 10 ? "Critical" : days <= 30 ? "Alert" : "OK";
            }
            if (i.Item?.ReorderLevel > 0 && i.Quantity <= i.Item.ReorderLevel)
                health = health == "Critical" ? "Critical" : "Alert";

            return new InventoryResponseDto(
                i.InventoryID, i.Item!.ItemName, i.Item.SKU,
                i.Location!.LocationCode, i.Location.Zone!.ZoneName,
                i.BatchNo, i.ExpiryDate?.ToString("dd MMM yyyy"),
                i.Quantity, i.ReservedQty, i.Quantity - i.ReservedQty, health);
        }
    }
}