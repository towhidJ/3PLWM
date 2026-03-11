using System;
using System.Collections.Generic;
using System.Text;
using Warehouse.Application.DTOs;

namespace Warehouse.Application.IService
{
    public interface IEmailService
    {
        Task SendInvoiceEmailAsync(string toEmail, string tenantName, int billId, decimal amount);
        Task SendExpiryAlertEmailAsync(string toEmail, List<ExpiryAlertDto> alerts);
    }
}
