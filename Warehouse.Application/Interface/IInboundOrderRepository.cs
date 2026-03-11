using System;
using System.Collections.Generic;
using System.Text;
using Warehouse.Domain.Entities;

namespace Warehouse.Application.Interface
{
    public interface IInboundOrderRepository : IRepository<InboundOrder>
    {
        Task<InboundOrder?> GetWithLinesAsync(int orderId);
        Task<List<InboundOrder>> GetByTenantAsync(int tenantID, string? status = null);
        Task<List<InboundOrder>> GetPendingAsync();
        Task<string> GenerateOrderNoAsync();
    }
}
