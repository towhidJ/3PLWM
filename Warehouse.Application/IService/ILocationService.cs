using System;
using System.Collections.Generic;
using System.Text;
using Warehouse.Application.DTOs;

namespace Warehouse.Application.IService
{
    public interface ILocationService
    {
        Task<List<LocationResponseDto>> GetAllAsync(string? zoneCode, bool? onlyEmpty);
        Task<LocationResponseDto?> GetByIdAsync(int id);
        Task<LocationResponseDto> CreateAsync(LocationCreateDto dto);
        Task<List<ZoneUtilDto>> GetZoneUtilizationAsync();
    }
}
