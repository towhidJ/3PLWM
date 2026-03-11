using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;
using Warehouse.Application.Interface;
using Warehouse.Domain.Entities;
using Warehouse.Infrastructure.Data;

namespace Warehouse.Infrastructure.Repository
{
    public class TenantRepository : Repository<Tenant>, ITenantRepository
    {
        public TenantRepository(WmsDbContext db) : base(db) { }

        public async Task<Tenant?> GetWithStatsAsync(int tenantID)
            => await _db.Tenants
                .Include(t => t.Locations)
                .Include(t => t.Billings)
                .FirstOrDefaultAsync(t => t.TenantID == tenantID);

        public async Task<List<Tenant>> GetActiveTenantsAsync()
            => await _db.Tenants.Where(t => t.IsActive).OrderBy(t => t.TenantName).ToListAsync();

        public async Task<bool> EmailExistsAsync(string email, int? excludeId = null)
            => await _db.Tenants.AnyAsync(t =>
                t.ContactEmail == email && (excludeId == null || t.TenantID != excludeId));
    }
}
