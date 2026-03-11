using System;
using System.Collections.Generic;
using System.Text;
using Warehouse.Application.DTOs;

namespace Warehouse.Application.IService
{
    public interface IInventoryService
    {
        Task<PagedResult<InventoryResponseDto>> GetByTenantAsync(int tenantID, QueryParams q);
        Task<List<InventoryResponseDto>> GetByItemAsync(int itemID, int tenantID);
        Task<List<ExpiryAlertDto>> GetExpiryAlertsAsync(int daysAhead);
        Task AdjustStockAsync(StockAdjustDto dto, string username);
    }
}
