using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Warehouse.Application.DTOs;
using Warehouse.Application.Interface;
using Warehouse.Application.IService;
using Warehouse.Infrastructure.Data;

namespace Warehouse.Infrastructure.Service
{
    public class DashboardService : IDashboardService
    {
        private readonly WmsDbContext _db;
        private readonly ILocationRepository _locRepo;
        private readonly IBillingRepository _billRepo;
        private readonly IInventoryRepository _invRepo;

        public DashboardService(WmsDbContext db, ILocationRepository locRepo,
            IBillingRepository billRepo, IInventoryRepository invRepo)
        { _db = db; _locRepo = locRepo; _billRepo = billRepo; _invRepo = invRepo; }

        public async Task<DashboardSummaryDto> GetAdminDashboardAsync()
        {
            var now = DateTime.UtcNow;
            var totalTenants = await _db.Tenants.CountAsync(t => t.IsActive);
            var zoneStats = await _locRepo.GetZoneUtilizationAsync();
            var totalLocs = await _db.Locations.CountAsync(l => l.IsActive);
            var usedLocs = await _db.Locations.CountAsync(l => l.IsOccupied && l.IsActive);
            var expiryAlerts = await _invRepo.GetExpiryAlertsAsync(30);
            var pendingInbound = await _db.InboundOrders.CountAsync(o => o.Status == "Pending");
            var pendingOutbound = await _db.OutboundOrders.CountAsync(o => o.Status == "Pending");
            var revenueChart = await _billRepo.GetRevenueChartAsync(6);

            // Current month revenue
            var monthRev = await _db.Billings
                .Where(b => b.BillingMonth == now.Month && b.BillingYear == now.Year)
                .SumAsync(b => b.StorageTotal + b.InboundTotal + b.OutboundTotal + b.VASTotal);

            var topAlerts = expiryAlerts.Take(5).Select(a => new ExpiryAlertDto(
                a.Item!.ItemName, a.Item.SKU, a.BatchNo,
                a.Tenant!.TenantName, a.ExpiryDate!.Value.ToString("dd MMM yyyy"),
                (a.ExpiryDate!.Value.ToDateTime(TimeOnly.MinValue) - DateTime.UtcNow).Days,
                a.Quantity, a.Location!.LocationCode
            )).ToList();

            return new DashboardSummaryDto(
                totalTenants, monthRev, usedLocs, totalLocs,
                totalLocs > 0 ? Math.Round((decimal)usedLocs / totalLocs * 100, 1) : 0,
                expiryAlerts.Count, pendingInbound, pendingOutbound,
                zoneStats, topAlerts, revenueChart);
        }

        public async Task<TenantDashboardDto> GetTenantDashboardAsync(int tenantID)
        {
            var inv = await _invRepo.GetByTenantAsync(tenantID);
            var bills = await _billRepo.GetByTenantAsync(tenantID);
            var alerts = await _invRepo.GetExpiryAlertsAsync(30);
            var tenantAlerts = alerts.Where(a => a.TenantID == tenantID).ToList();

            var tenant = await _db.Tenants.FindAsync(tenantID);
            var locs = await _db.Locations.CountAsync(l => l.CurrentTenantID == tenantID && l.IsOccupied);
            decimal estimate = locs * (tenant?.FixedTakRate ?? 0);

            var byZone = inv.GroupBy(i => i.Location!.Zone!.ZoneName)
                .Select(g => (object)new { Zone = g.Key, TotalQty = g.Sum(i => i.Quantity) })
                .ToList();

            return new TenantDashboardDto(
                inv.Select(i => i.ItemID).Distinct().Count(),
                inv.Sum(i => i.Quantity), locs, estimate,
                tenantAlerts.Select(a => new ExpiryAlertDto(
                    a.Item!.ItemName, a.Item.SKU, a.BatchNo, a.Tenant!.TenantName,
                    a.ExpiryDate!.Value.ToString("dd MMM yyyy"),
                    (a.ExpiryDate!.Value.ToDateTime(TimeOnly.MinValue) - DateTime.UtcNow).Days,
                    a.Quantity, a.Location!.LocationCode)).ToList(),
                byZone,
                bills.Take(3).Select(b => new BillingResponseDto(
                    b.BillID, tenant?.TenantName ?? "", b.BillingMonth, b.BillingYear,
                    b.StorageTotal, b.InboundTotal, b.OutboundTotal, b.VASTotal,
                    b.Discount, b.TaxAmount, b.GrandTotal, b.PaidAmount, b.Status,
                    b.SentToEmail, b.BillDate, b.DueDate, new List<BillingLineDto>())
                ).ToList()
            );
        }
    }

}
