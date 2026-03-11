using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;
using Warehouse.Application.Interface;
using Warehouse.Domain.Entities;
using Warehouse.Infrastructure.Data;

namespace Warehouse.Infrastructure.Repository
{
    public class InboundOrderRepository : Repository<InboundOrder>, IInboundOrderRepository
    {
        public InboundOrderRepository(WmsDbContext db) : base(db) { }

        public async Task<InboundOrder?> GetWithLinesAsync(int orderId)
            => await _db.InboundOrders
                .Include(o => o.Tenant)
                .Include(o => o.Lines).ThenInclude(l => l.Item)
                .Include(o => o.Lines).ThenInclude(l => l.ActualLocation)
                .Include(o => o.Lines).ThenInclude(l => l.SuggestedLocation)
                .FirstOrDefaultAsync(o => o.InboundOrderID == orderId);

        public async Task<List<InboundOrder>> GetByTenantAsync(int tenantID, string? status = null)
            => await _db.InboundOrders
                .Where(o => o.TenantID == tenantID &&
                            (status == null || o.Status == status))
                .OrderByDescending(o => o.CreatedAt)
                .ToListAsync();

        public async Task<List<InboundOrder>> GetPendingAsync()
            => await _db.InboundOrders
                .Include(o => o.Tenant)
                .Where(o => o.Status == "Pending" || o.Status == "In Transit")
                .OrderBy(o => o.ExpectedDate)
                .ToListAsync();

        public async Task<string> GenerateOrderNoAsync()
        {
            var today = DateTime.UtcNow;
            var count = await _db.InboundOrders.CountAsync(o =>
                o.CreatedAt.Year == today.Year) + 1;
            return $"IN-{today.Year}-{count:D4}";
        }
    }
}
