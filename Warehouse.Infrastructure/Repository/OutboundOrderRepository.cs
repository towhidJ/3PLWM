using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Warehouse.Application.Interface;
using Warehouse.Domain.Entities;
using Warehouse.Infrastructure.Data;

namespace Warehouse.Infrastructure.Repository
{
    public class OutboundOrderRepository : Repository<OutboundOrder>, IOutboundOrderRepository
    {
        public OutboundOrderRepository(WmsDbContext db) : base(db) { }

        public async Task<OutboundOrder?> GetWithLinesAsync(int orderId)
            => await _db.OutboundOrders
                .Include(o => o.Tenant)
                .Include(o => o.Lines).ThenInclude(l => l.Item)
                .Include(o => o.Lines).ThenInclude(l => l.PickLocation)
                .ThenInclude(loc => loc!.Zone)
                .FirstOrDefaultAsync(o => o.OutboundOrderID == orderId);

        public async Task<List<OutboundOrder>> GetByTenantAsync(int tenantID, string? status = null)
            => await _db.OutboundOrders
                .Include(o => o.Lines)
                .Where(o => o.TenantID == tenantID &&
                            (status == null || o.Status == status))
                .OrderByDescending(o => o.CreatedAt)
                .ToListAsync();

        public async Task<string> GenerateOrderNoAsync()
        {
            var today = DateTime.UtcNow;
            var prefix = $"OUT{today:yyyyMMdd}";

            // Concurrency নিরাপদ রাখতে কাউন্ট নেওয়া
            var count = await _db.OutboundOrders
                .Where(o => o.OrderNo.StartsWith(prefix))
                .CountAsync();

            return $"{prefix}{(count + 1):D4}"; // Example: OUT202310270001
        }
    }
}
