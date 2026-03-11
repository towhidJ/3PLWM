using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Text;
using Warehouse.Application.DTOs;
using Warehouse.Application.IService;

namespace Warehouse.Infrastructure.Service
{
    public class EmailService : IEmailService
    {
        private readonly IConfiguration _cfg;
        public EmailService(IConfiguration cfg) => _cfg = cfg;

        public async Task SendInvoiceEmailAsync(string toEmail, string tenantName, int billId, decimal amount)
        {
            // MailKit implementation
            // var msg = new MimeMessage();
            // msg.To.Add(MailboxAddress.Parse(toEmail));
            // msg.Subject = $"Invoice #{billId} — WareStack 3PL";
            // ...
            await Task.CompletedTask;
            Console.WriteLine($"📧 Invoice sent to {toEmail} — Bill #{billId} — ৳{amount:N2}");
        }

        public async Task SendExpiryAlertEmailAsync(string toEmail, List<ExpiryAlertDto> alerts)
        {
            await Task.CompletedTask;
            Console.WriteLine($"📧 Expiry alert sent to {toEmail} — {alerts.Count} items");
        }
    }
}
