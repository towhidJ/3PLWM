using System;
using System.Collections.Generic;
using System.Text;
using Warehouse.Domain.Entities;

namespace Warehouse.Application.Interface
{
    public interface IInventoryRepository : IRepository<Inventory>
    {
        Task<List<Inventory>> GetByTenantAsync(int tenantID);
        Task<List<Inventory>> GetByItemAsync(int itemID, int tenantID);
        Task<List<Inventory>> GetFIFOBatchesAsync(int itemID, int tenantID);
        Task<List<Inventory>> GetExpiryAlertsAsync(int daysAhead = 30);
        Task<Inventory?> FindExactAsync(int tenantID, int itemID, int locationID, string? batchNo);
        Task<int> GetTotalStockAsync(int itemID, int tenantID);
    }
}
