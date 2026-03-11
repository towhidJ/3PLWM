using System;
using System.Collections.Generic;
using System.Text;
using Warehouse.Application.DTOs;
using Warehouse.Domain.Entities;

namespace Warehouse.Application.Interface
{
    public interface IBillingRepository : IRepository<Billing>
    {
        Task<Billing?> GetWithLinesAsync(int billID);
        Task<List<Billing>> GetByTenantAsync(int tenantID);
        Task<List<Billing>> GetUnpaidAsync();
        Task<bool> BillExistsAsync(int tenantID, int month, int year);
        Task<decimal> GetOutstandingBalanceAsync(int tenantID);
        Task<List<RevenueChartDto>> GetRevenueChartAsync(int months = 6);
    }
}
