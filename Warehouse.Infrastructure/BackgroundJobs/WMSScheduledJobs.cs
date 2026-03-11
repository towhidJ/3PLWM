using System;
using System.Collections.Generic;
using System.Text;
using Warehouse.Application.IService;
using Hangfire;
namespace Warehouse.Infrastructure.BackgroundJobs
{
    public class WMSScheduledJobs
    {
        private readonly IBillingService _billing;
        private readonly IEmailService _email;
        private readonly IInventoryService _inv;

        public WMSScheduledJobs(IBillingService billing, IEmailService email,
            IInventoryService inv)
        { _billing = billing; _email = email; _inv = inv; }

        // ── Runs every night at 23:59 — takes occupancy snapshot ──
        [AutomaticRetry(Attempts = 3)]
        public async Task TakeDailyOccupancySnapshot()
        {
            var results = await _billing.TakeDailySnapshotAsync(DateTime.UtcNow);
            Console.WriteLine($"[{DateTime.UtcNow:dd-MMM HH:mm}] ✅ Daily snapshot: {results.Count} tenant records saved");
        }

        // ── Runs on 1st of every month — generates all bills ──
        [AutomaticRetry(Attempts = 2)]
        public async Task GenerateMonthlyBillsForAll()
        {
            var prev = DateTime.UtcNow.AddMonths(-1);
            await _billing.GenerateAllBillsAsync(prev.Month, prev.Year);
            Console.WriteLine($"[{DateTime.UtcNow:dd-MMM HH:mm}] ✅ Monthly bills generated for {prev:MMM yyyy}");
        }

        // ── Runs every morning at 8AM — expiry alert emails ──
        [AutomaticRetry(Attempts = 2)]
        public async Task SendExpiryAlertEmails()
        {
            var alerts = await _inv.GetExpiryAlertsAsync(30);
            if (alerts.Any())
            {
                // Group by tenant and send
                var grouped = alerts.GroupBy(a => a.TenantName);
                foreach (var grp in grouped)
                    Console.WriteLine($"⚠ Expiry alert: {grp.Count()} items for {grp.Key}");
            }
            Console.WriteLine($"[{DateTime.UtcNow:dd-MMM HH:mm}] ✅ Expiry alerts processed");
        }

        public static void RegisterRecurringJobs()
        {
           
            RecurringJob.AddOrUpdate<WMSScheduledJobs>(
                "daily-occupancy-snapshot",
                j => j.TakeDailyOccupancySnapshot(),
                "55 23 * * *",
                new RecurringJobOptions { TimeZone = TimeZoneInfo.FindSystemTimeZoneById("Bangladesh Standard Time") }
            );

            RecurringJob.AddOrUpdate<WMSScheduledJobs>(
                "monthly-bill-generation",
                j => j.GenerateMonthlyBillsForAll(),
                "5 0 1 * *"
            );

            RecurringJob.AddOrUpdate<WMSScheduledJobs>(
                "expiry-alert-emails",
                j => j.SendExpiryAlertEmails(),
                "0 8 * * *"
            );
        }
    }
}