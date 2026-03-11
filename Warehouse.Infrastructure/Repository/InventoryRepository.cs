using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;
using Warehouse.Application.Interface;
using Warehouse.Domain.Entities;
using Warehouse.Infrastructure.Data;

namespace Warehouse.Infrastructure.Repository
{
    public class InventoryRepository : Repository<Inventory>, IInventoryRepository
    {
        public InventoryRepository(WmsDbContext db) : base(db) { }

        public async Task<List<Inventory>> GetByTenantAsync(int tenantID)
            => await _db.Inventories
                .Include(i => i.Item).ThenInclude(i => i!.Category)
                .Include(i => i.Location).ThenInclude(l => l!.Zone)
                .Where(i => i.TenantID == tenantID && i.Quantity > 0)
                .OrderBy(i => i.Item!.ItemName)
                .ToListAsync();

        public async Task<List<Inventory>> GetByItemAsync(int itemID, int tenantID)
            => await _db.Inventories
                .Include(i => i.Location).ThenInclude(l => l!.Zone)
                .Where(i => i.ItemID == itemID && i.TenantID == tenantID && i.Quantity > 0)
                .ToListAsync();

        public IQueryable<Inventory> GetInventoryQueryable(int tenantID)
        {
            return _db.Inventories
                .Include(i => i.Item)
                .Include(i => i.Location).ThenInclude(l => l.Zone)
                .Where(i => i.TenantID == tenantID && i.Quantity > 0)
                .AsNoTracking(); // পারফরম্যান্সের জন্য
        }

        public async Task<List<Inventory>> GetFIFOBatchesAsync(int itemID, int tenantID)
        {
            return await _db.Inventories
                .Include(i => i.Item)
                .Include(i => i.Location).ThenInclude(l => l!.Zone)
                .Where(i => i.ItemID == itemID && i.TenantID == tenantID && (i.Quantity - i.ReservedQty) > 0)
                // ৩পিএল-এ FIFO খুব জরুরি: যার মেয়াদ আগে শেষ হবে বা যা আগে ঢুকেছে তা আগে বের হবে
                .OrderBy(i => i.ExpiryDate ?? DateOnly.MaxValue)
                .ThenBy(i => i.MfgDate)
                .ToListAsync();
        }
        public async Task<List<Inventory>> GetExpiryAlertsAsync(int daysAhead = 30)
        {
            var cutoff = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(daysAhead));
            return await _db.Inventories
                .Include(i => i.Item)
                .Include(i => i.Location)
                .Include(i => i.Tenant)
                .Where(i => i.ExpiryDate != null && i.ExpiryDate <= cutoff && i.Quantity > 0)
                .OrderBy(i => i.ExpiryDate)
                .ToListAsync();
        }

        public async Task<Inventory?> FindExactAsync(int tenantID, int itemID, int locationID, string? batchNo)
            => await _db.Inventories.FirstOrDefaultAsync(i =>
                i.TenantID == tenantID && i.ItemID == itemID &&
                i.LocationID == locationID && i.BatchNo == batchNo);

        public async Task<int> GetTotalStockAsync(int itemID, int tenantID)
            => await _db.Inventories
                .Where(i => i.ItemID == itemID && i.TenantID == tenantID && i.Quantity > 0)
                .SumAsync(i => i.Quantity);
    }
}
