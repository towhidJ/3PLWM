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
    public class BillingService : IBillingService
    {
        private readonly IBillingRepository _repo;
        private readonly ITenantRepository _tenantRepo;
        private readonly ILocationRepository _locRepo;
        private readonly WmsDbContext _db;
        private readonly IEmailService _email;

        public BillingService(IBillingRepository repo, ITenantRepository tenantRepo,
            ILocationRepository locRepo, WmsDbContext db, IEmailService email)
        { _repo = repo; _tenantRepo = tenantRepo; _locRepo = locRepo; _db = db; _email = email; }

        public async Task<List<DailyStorageResult>> TakeDailySnapshotAsync(DateTime? date = null)
        {
            var snapDate = DateOnly.FromDateTime(date ?? DateTime.UtcNow);
            var results = new List<DailyStorageResult>();

            var occupied = await _db.Locations
                .Include(l => l.LocationType)
                .Include(l => l.CurrentTenant)
                .Where(l => l.IsOccupied && l.CurrentTenantID != null && l.IsActive)
                .GroupBy(l => l.CurrentTenantID!)
                .ToListAsync();

            foreach (var grp in occupied)
            {
                int tenantID = grp.Key!.Value;
                var tenant = await _tenantRepo.GetByIdAsync(tenantID);
                if (tenant == null || !tenant.IsActive) continue;

                decimal dayCharge = 0; int taks = 0; decimal sqft = 0;

                foreach (var loc in grp)
                {
                    // Skip if already snapshotted today
                    bool exists = await _db.DailyOccupancySnapshots.AnyAsync(s =>
                        s.SnapshotDate == snapDate &&
                        s.TenantID == tenantID &&
                        s.LocationID == loc.LocationID);
                    if (exists) continue;

                    var daysInMonth = DateTime.DaysInMonth(snapDate.Year, snapDate.Month);
                    decimal charge = GetDailyStorageRate(tenant, loc, daysInMonth);

                    dayCharge += charge; taks++;
                    sqft += loc.LocationType!.BillingUnit == "per_sqft" ? loc.TotalSqFt : 0;

                    _db.DailyOccupancySnapshots.Add(new DailyOccupancySnapshot
                    {
                        SnapshotDate = snapDate,
                        TenantID = tenantID,
                        LocationID = loc.LocationID,
                        OccupiedSqFt = loc.TotalSqFt,
                        StorageCharge = charge
                    });
                }

                results.Add(new DailyStorageResult(
                    snapDate.ToDateTime(TimeOnly.MinValue),
                    tenantID, tenant.TenantName, taks, sqft, dayCharge));
            }

            await _db.SaveChangesAsync();
            return results;
        }

        public async Task<BillingResponseDto> GenerateBillAsync(int tenantID, int month, int year)
        {
            if (await _repo.BillExistsAsync(tenantID, month, year))
                throw new InvalidOperationException($"Bill already exists for {month}/{year}");

            var tenant = await _tenantRepo.GetByIdAsync(tenantID)
                ?? throw new KeyNotFoundException("Tenant not found");

            var start = new DateTime(year, month, 1, 0, 0, 0, DateTimeKind.Utc);
            var end = start.AddMonths(1).AddTicks(-1);
            var lines = new List<BillingLineItem>();
            decimal storage = 0, inbound = 0, outbound = 0, vas = 0;

            // 1. Storage (always from occupancy days)
            var snaps = await _db.DailyOccupancySnapshots
                .Include(s => s.Location)
                .ThenInclude(l => l!.LocationType)
                .Where(s => s.TenantID == tenantID &&
                            s.SnapshotDate >= DateOnly.FromDateTime(start) &&
                            s.SnapshotDate <= DateOnly.FromDateTime(end))
                .GroupBy(s => s.LocationID)
                .Select(g => new
                {
                    g.Key,
                    Total = g.Sum(x => x.StorageCharge),
                    Days = g.Count(),
                    LocCode = g.Select(x => x.Location!.LocationCode).FirstOrDefault()
                })
                .ToListAsync();

            if (snaps.Any())
            {
                foreach (var s in snaps)
                {
                    storage += s.Total;
                    lines.Add(new BillingLineItem
                    {
                        ChargeType = "Storage",
                        Description = $"Storage — {s.LocCode} ({s.Days} days)",
                        Quantity = s.Days,
                        UnitRate = s.Days > 0 ? s.Total / s.Days : 0,
                        Amount = s.Total
                    });
                }
            }
            else
            {
                var logs = await _db.RentalLogs
                    .Include(r => r.Location)
                    .ThenInclude(l => l!.LocationType)
                    .Where(r => r.TenantID == tenantID &&
                                r.StartDate <= end &&
                                (r.EndDate == null || r.EndDate >= start))
                    .ToListAsync();

                var daysInMonth = DateTime.DaysInMonth(year, month);
                var grouped = logs
                    .Where(l => l.Location != null)
                    .GroupBy(l => l.LocationID);

                foreach (var g in grouped)
                {
                    var sample = g.First();
                    var loc = sample.Location!;
                    var occupiedDates = new HashSet<DateOnly>();

                    foreach (var log in g)
                    {
                        var overlapStart = log.StartDate < start ? start : log.StartDate;
                        var overlapEnd = (log.EndDate ?? end) > end ? end : (log.EndDate ?? end);
                        if (overlapEnd < overlapStart) continue;

                        var cur = DateOnly.FromDateTime(overlapStart);
                        var last = DateOnly.FromDateTime(overlapEnd);
                        while (cur <= last)
                        {
                            occupiedDates.Add(cur);
                            cur = cur.AddDays(1);
                        }
                    }

                    if (occupiedDates.Count == 0) continue;

                    var dailyRate = GetDailyStorageRate(tenant, loc, daysInMonth);
                    var amount = occupiedDates.Count * dailyRate;
                    storage += amount;
                    lines.Add(new BillingLineItem
                    {
                        ChargeType = "Storage",
                        Description = $"Storage — {loc.LocationCode} ({occupiedDates.Count} days)",
                        Quantity = occupiedDates.Count,
                        UnitRate = dailyRate,
                        Amount = amount,
                        ReferenceDate = DateOnly.FromDateTime(start)
                    });
                }

                // Final fallback: current occupied locations (for legacy data without snapshots/logs)
                if (!lines.Any(l => l.ChargeType == "Storage"))
                {
                    var occupiedLocs = await _db.Locations
                        .Include(l => l.LocationType)
                        .Where(l => l.CurrentTenantID == tenantID && l.IsOccupied && l.IsActive)
                        .ToListAsync();

                    foreach (var loc in occupiedLocs)
                    {
                        var alloc = loc.AllocationDate ?? start;
                        var overlapStart = alloc < start ? start : alloc;
                        var overlapEnd = end;
                        if (overlapEnd < overlapStart) continue;

                        var days = (int)(DateOnly.FromDateTime(overlapEnd).DayNumber -
                                         DateOnly.FromDateTime(overlapStart).DayNumber) + 1;
                        if (days <= 0) continue;

                        var dailyRate = GetDailyStorageRate(tenant, loc, daysInMonth);
                        var amount = days * dailyRate;
                        storage += amount;
                        lines.Add(new BillingLineItem
                        {
                            ChargeType = "Storage",
                            Description = $"Storage (occupied fallback) — {loc.LocationCode} ({days} days)",
                            Quantity = days,
                            UnitRate = dailyRate,
                            Amount = amount,
                            ReferenceDate = DateOnly.FromDateTime(overlapStart)
                        });
                    }
                }
            }

            // 2. Inbound
            var inOrders = await _db.InboundOrders
                .Where(o => o.TenantID == tenantID &&
                            o.ReceivedDate >= start && o.ReceivedDate <= end &&
                            o.Status == "Completed")
                .ToListAsync();
            foreach (var o in inOrders)
            {
                inbound += tenant.InboundRate;
                lines.Add(new BillingLineItem
                {
                    ChargeType = "Inbound",
                    Description = $"Inbound Handling — {o.OrderNo} ({o.TotalItems} items)",
                    Quantity = 1,
                    UnitRate = tenant.InboundRate,
                    Amount = tenant.InboundRate,
                    ReferenceDate = DateOnly.FromDateTime(o.ReceivedDate!.Value)
                });
            }

            // 3. Outbound
            var outOrders = await _db.OutboundOrders
                .Include(o => o.Lines)
                .Where(o => o.TenantID == tenantID &&
                            o.DispatchedDate >= start && o.DispatchedDate <= end &&
                            o.Status == "Dispatched")
                .ToListAsync();
            foreach (var o in outOrders)
            {
                int lineCount = o.Lines.Count;
                decimal charge = lineCount * tenant.OutboundRate;
                outbound += charge;
                lines.Add(new BillingLineItem
                {
                    ChargeType = "Outbound",
                    Description = $"Outbound Picking — {o.OrderNo} ({lineCount} lines)",
                    Quantity = lineCount,
                    UnitRate = tenant.OutboundRate,
                    Amount = charge,
                    ReferenceDate = DateOnly.FromDateTime(o.DispatchedDate!.Value)
                });
            }

            // 4. VAS
            var vasOrders = await _db.VASOrders
                .Where(v => v.TenantID == tenantID &&
                            v.CompletedDate >= start && v.CompletedDate <= end &&
                            v.Status == "Completed")
                .ToListAsync();
            foreach (var v in vasOrders)
            {
                decimal charge = v.Quantity * v.UnitRate;
                vas += charge;
                lines.Add(new BillingLineItem
                {
                    ChargeType = "VAS",
                    Description = $"{v.ServiceType} — {v.Description} (×{v.Quantity})",
                    Quantity = v.Quantity,
                    UnitRate = v.UnitRate,
                    Amount = charge,
                    ReferenceDate = DateOnly.FromDateTime(v.CompletedDate!.Value)
                });
            }

            // 5. Tax (15% VAT)
            decimal taxable = storage + inbound + outbound + vas;
            decimal tax = Math.Round(taxable * 0.15m, 2);

            var bill = new Billing
            {
                TenantID = tenantID,
                BillingMonth = month,
                BillingYear = year,
                DueDate = DateTime.UtcNow.AddDays(15),
                StorageTotal = storage,
                InboundTotal = inbound,
                OutboundTotal = outbound,
                VASTotal = vas,
                TaxPercent = 15,
                TaxAmount = tax,
                LineItems = lines
            };
            await _repo.AddAsync(bill);
            await _repo.SaveChangesAsync();

            // Email
            if (!string.IsNullOrEmpty(tenant.ContactEmail))
            {
                await _email.SendInvoiceEmailAsync(
                    tenant.ContactEmail, tenant.TenantName,
                    bill.BillID, storage + inbound + outbound + vas + tax);
                bill.SentToEmail = true; bill.SentAt = DateTime.UtcNow;
                await _repo.SaveChangesAsync();
            }

            return await GetBillAsync(bill.BillID) ?? throw new Exception("Bill save failed");
        }

        public async Task GenerateAllBillsAsync(int month, int year)
        {
            var tenants = await _tenantRepo.GetActiveTenantsAsync();
            foreach (var t in tenants)
            {
                try
                {
                    if (!await _repo.BillExistsAsync(t.TenantID, month, year))
                        await GenerateBillAsync(t.TenantID, month, year);
                }
                catch { /* log error */ }
            }
        }

        public async Task<BillingResponseDto?> GetBillAsync(int billID)
        {
            var b = await _repo.GetWithLinesAsync(billID);
            return b == null ? null : MapBillDto(b);
        }

        public async Task<List<BillingResponseDto>> GetTenantBillsAsync(int tenantID)
        {
            var bills = await _repo.GetByTenantAsync(tenantID);
            var result = new List<BillingResponseDto>();
            foreach (var b in bills)
                result.Add(await GetBillAsync(b.BillID) ?? throw new Exception("Mapping error"));
            return result;
        }

        public async Task<BillingResponseDto> RecordPaymentAsync(PaymentDto dto)
        {
            var bill = await _repo.GetWithLinesAsync(dto.BillID)
                ?? throw new KeyNotFoundException("Bill not found");

            bill.PaidAmount += dto.Amount;
            decimal grand = bill.StorageTotal + bill.InboundTotal + bill.OutboundTotal
                            + bill.VASTotal - bill.Discount + bill.TaxAmount;
            bill.Status = bill.PaidAmount >= grand ? "Paid"
                : bill.PaidAmount > 0 ? "Partial" : "Unpaid";

            await _repo.SaveChangesAsync();
            return MapBillDto(bill);
        }

        private static decimal GetDailyStorageRate(Tenant tenant, Location loc, int daysInMonth)
        {
            var unit = loc.LocationType?.BillingUnit?.Trim().ToLowerInvariant();
            var cycle = tenant.BillingCycle?.Trim().ToLowerInvariant();

            if (unit == "per_sqft")
                return loc.TotalSqFt * tenant.SqFtRate;

            if (cycle == "daily")
                return tenant.DailyTakRate > 0 ? tenant.DailyTakRate : (daysInMonth > 0 ? tenant.FixedTakRate / daysInMonth : 0);

            // Monthly / Fixed fallback for rack/tak
            var fixedPerDay = daysInMonth > 0 ? tenant.FixedTakRate / daysInMonth : 0;
            if (fixedPerDay > 0) return fixedPerDay;
            return tenant.DailyTakRate;
        }

        private static BillingResponseDto MapBillDto(Billing b) => new(
            b.BillID, b.Tenant!.TenantName, b.BillingMonth, b.BillingYear,
            b.StorageTotal, b.InboundTotal, b.OutboundTotal, b.VASTotal,
            b.Discount, b.TaxAmount,
            b.StorageTotal + b.InboundTotal + b.OutboundTotal + b.VASTotal - b.Discount + b.TaxAmount,
            b.PaidAmount, b.Status, b.SentToEmail, b.BillDate, b.DueDate,
            b.LineItems.Select(l => new BillingLineDto(
                l.ChargeType, l.Description, l.Quantity, l.UnitRate, l.Amount)).ToList()
        );
    }
}
