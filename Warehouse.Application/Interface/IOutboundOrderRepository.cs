using System;
using System.Collections.Generic;
using System.Text;
using Warehouse.Domain.Entities;

namespace Warehouse.Application.Interface
{
    public interface IOutboundOrderRepository : IRepository<OutboundOrder>
    {
        Task<OutboundOrder?> GetWithLinesAsync(int orderId);
        Task<List<OutboundOrder>> GetByTenantAsync(int tenantID, string? status = null);
        Task<string> GenerateOrderNoAsync();
    }
}
