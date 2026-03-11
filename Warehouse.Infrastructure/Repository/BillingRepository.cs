using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Warehouse.Application.DTOs;
using Warehouse.Application.Interface;
using Warehouse.Domain.Entities;
using Warehouse.Infrastructure.Data;

namespace Warehouse.Infrastructure.Repository
{
    public class BillingRepository : Repository<Billing>, IBillingRepository
    {
        public BillingRepository(WmsDbContext db) : base(db) { }

        public async Task<Billing?> GetWithLinesAsync(int billID)
            => await _db.Billings
                .Include(b => b.Tenant)
                .Include(b => b.LineItems)
                .FirstOrDefaultAsync(b => b.BillID == billID);

        public async Task<List<Billing>> GetByTenantAsync(int tenantID)
            => await _db.Billings
                .Where(b => b.TenantID == tenantID)
                .OrderByDescending(b => b.BillingYear)
                .ThenByDescending(b => b.BillingMonth)
                .ToListAsync();

        public async Task<List<Billing>> GetUnpaidAsync()
            => await _db.Billings
                .Include(b => b.Tenant)
                .Where(b => b.Status != "Paid")
                .OrderBy(b => b.DueDate)
                .ToListAsync();

        public async Task<bool> BillExistsAsync(int tenantID, int month, int year)
            => await _db.Billings.AnyAsync(b =>
                b.TenantID == tenantID && b.BillingMonth == month && b.BillingYear == year);

        public async Task<decimal> GetOutstandingBalanceAsync(int tenantID)
        {
            return await _db.Billings
                .Where(b => b.TenantID == tenantID && b.Status != "Paid")
                .SumAsync(b => (b.StorageTotal + b.InboundTotal + b.OutboundTotal + b.VASTotal + b.TaxAmount)
                               - (b.PaidAmount + b.Discount));
        }
        public async Task<List<RevenueChartDto>> GetRevenueChartAsync(int months = 6)
        {
            var from = DateTime.UtcNow.AddMonths(-months + 1);
            return await _db.Billings
                .Where(b => b.BillingYear > from.Year ||
                            (b.BillingYear == from.Year && b.BillingMonth >= from.Month))
                .GroupBy(b => new { b.BillingYear, b.BillingMonth })
                .OrderBy(g => g.Key.BillingYear).ThenBy(g => g.Key.BillingMonth)
                .Select(g => new RevenueChartDto(
                    $"{g.Key.BillingYear}-{g.Key.BillingMonth:D2}",
                    g.Sum(b => b.StorageTotal),
                    g.Sum(b => b.InboundTotal),
                    g.Sum(b => b.OutboundTotal),
                    g.Sum(b => b.VASTotal)
                )).ToListAsync();
        }
    }
}
