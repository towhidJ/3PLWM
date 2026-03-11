using System;
using System.Collections.Generic;
using System.Text;
using Warehouse.Application.DTOs;

namespace Warehouse.Application.IService
{
    public interface IBillingService
    {
        Task<BillingResponseDto> GenerateBillAsync(int tenantID, int month, int year);
        Task GenerateAllBillsAsync(int month, int year);
        Task<BillingResponseDto?> GetBillAsync(int billID);
        Task<List<BillingResponseDto>> GetTenantBillsAsync(int tenantID);
        Task<BillingResponseDto> RecordPaymentAsync(PaymentDto dto);
        Task<List<DailyStorageResult>> TakeDailySnapshotAsync(DateTime? date = null);
    }
}
