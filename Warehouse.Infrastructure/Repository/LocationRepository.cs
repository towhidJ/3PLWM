using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;
using Warehouse.Application.DTOs;
using Warehouse.Application.Interface;
using Warehouse.Domain.Entities;
using Warehouse.Infrastructure.Data;

namespace Warehouse.Infrastructure.Repository
{
    public class LocationRepository : Repository<Location>, ILocationRepository
    {
        public LocationRepository(WmsDbContext db) : base(db) { }

        public async Task<List<Location>> GetByZoneAsync(int zoneID)
            => await _db.Locations
                .Include(l => l.LocationType)
                .Where(l => l.ZoneID == zoneID && l.IsActive)
                .OrderBy(l => l.LocationCode)
                .ToListAsync();

        public async Task<List<Location>> GetEmptyLocationsAsync(string? zoneCode = null)
            => await _db.Locations
                .Include(l => l.Zone)
                .Include(l => l.LocationType)
                .Where(l => !l.IsOccupied && l.IsActive &&
                            (zoneCode == null || l.Zone!.ZoneCode == zoneCode))
                .OrderBy(l => l.LocationCode)
                .ToListAsync();

        public async Task<List<Location>> GetByTenantAsync(int tenantID)
            => await _db.Locations
                .Include(l => l.Zone)
                .Include(l => l.LocationType)
                .Where(l => l.CurrentTenantID == tenantID && l.IsOccupied)
                .ToListAsync();

        public async Task<Location?> GetWithDetailsAsync(int locationID)
            => await _db.Locations
                .Include(l => l.Zone)
                .Include(l => l.LocationType)
                .Include(l => l.CurrentTenant)
                .Include(l => l.Inventories).ThenInclude(i => i.Item)
                .FirstOrDefaultAsync(l => l.LocationID == locationID);

        public async Task<bool> CodeExistsAsync(string code, int? excludeId = null)
            => await _db.Locations.AnyAsync(l =>
                l.LocationCode == code && (excludeId == null || l.LocationID != excludeId));

        public async Task<List<ZoneUtilDto>> GetZoneUtilizationAsync()
            => await _db.Zones
                .Select(z => new ZoneUtilDto(
                    z.ZoneName, z.ZoneCode,
                    z.Locations.Where(l => l.IsOccupied).Sum(l => l.TotalSqFt),
                    z.TotalSqFt,
                    z.TotalSqFt > 0
                        ? Math.Round(z.Locations.Where(l => l.IsOccupied).Sum(l => l.TotalSqFt) / z.TotalSqFt * 100, 1)
                        : 0
                )).ToListAsync();
    }

}
