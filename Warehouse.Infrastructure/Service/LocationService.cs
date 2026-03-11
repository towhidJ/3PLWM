using System;
using System.Collections.Generic;
using System.Text;
using Warehouse.Application.DTOs;
using Warehouse.Application.Interface;
using Warehouse.Application.IService;
using Warehouse.Domain.Entities;

namespace Warehouse.Infrastructure.Service
{
    public class LocationService : ILocationService
    {
        private readonly ILocationRepository _repo;

        public LocationService(ILocationRepository repo) => _repo = repo;

        public async Task<List<LocationResponseDto>> GetAllAsync(string? zoneCode, bool? onlyEmpty)
        {
            List<Location> locs;
            if (onlyEmpty == true)
                locs = await _repo.GetEmptyLocationsAsync(zoneCode);
            else if (!string.IsNullOrEmpty(zoneCode))
            {
                var zone = (await _repo.GetAllAsync())
                    .Where(l => l.Zone?.ZoneCode == zoneCode).ToList();
                locs = zone;
            }
            else
                locs = await _repo.GetAllAsync();

            return locs.Select(MapDto).ToList();
        }

        public async Task<LocationResponseDto?> GetByIdAsync(int id)
        {
            var loc = await _repo.GetWithDetailsAsync(id);
            return loc == null ? null : MapDto(loc);
        }

        public async Task<LocationResponseDto> CreateAsync(LocationCreateDto dto)
        {
            if (await _repo.CodeExistsAsync(dto.LocationCode))
                throw new InvalidOperationException($"Location code {dto.LocationCode} already exists");

            var loc = new Location
            {
                ZoneID = dto.ZoneID,
                TypeID = dto.TypeID,
                ParentLocationID = dto.ParentLocationID,
                LocationCode = dto.LocationCode,
                AisleNo = dto.AisleNo,
                RackNo = dto.RackNo,
                TakNo = dto.TakNo,
                TotalSqFt = dto.TotalSqFt,
                MaxWeightKG = dto.MaxWeightKG
            };
            await _repo.AddAsync(loc);
            await _repo.SaveChangesAsync();
            return MapDto(loc);
        }

        public async Task<List<ZoneUtilDto>> GetZoneUtilizationAsync()
            => await _repo.GetZoneUtilizationAsync();

        private static LocationResponseDto MapDto(Location l) => new(
            l.LocationID, l.LocationCode,
            l.Zone?.ZoneName ?? "", l.LocationType?.TypeName ?? "",
            l.IsOccupied, l.CurrentTenant?.TenantName,
            l.TotalSqFt, l.AllocationDate);
    }
}
