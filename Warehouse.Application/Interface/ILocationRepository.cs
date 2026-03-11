using System;
using System.Collections.Generic;
using System.Text;
using Warehouse.Application.DTOs;
using Warehouse.Domain.Entities;

namespace Warehouse.Application.Interface
{
    public interface ILocationRepository : IRepository<Location>
    {
        Task<List<Location>> GetByZoneAsync(int zoneID);
        Task<List<Location>> GetEmptyLocationsAsync(string? zoneCode = null);
        Task<List<Location>> GetByTenantAsync(int tenantID);
        Task<Location?> GetWithDetailsAsync(int locationID);
        Task<bool> CodeExistsAsync(string code, int? excludeId = null);
        Task<List<ZoneUtilDto>> GetZoneUtilizationAsync();
    }
}
