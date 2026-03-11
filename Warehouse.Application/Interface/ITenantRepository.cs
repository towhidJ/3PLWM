using System;
using System.Collections.Generic;
using System.Text;
using Warehouse.Domain.Entities;

namespace Warehouse.Application.Interface
{
    public interface ITenantRepository : IRepository<Tenant>
    {
        Task<Tenant?> GetWithStatsAsync(int tenantID);
        Task<List<Tenant>> GetActiveTenantsAsync();
        Task<bool> EmailExistsAsync(string email, int? excludeId = null);
    }

}
