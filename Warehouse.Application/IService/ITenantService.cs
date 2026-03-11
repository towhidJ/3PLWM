using System;
using System.Collections.Generic;
using System.Text;
using Warehouse.Application.DTOs;

namespace Warehouse.Application.IService
{
    public interface ITenantService
    {
        Task<PagedResult<TenantResponseDto>> GetAllAsync(QueryParams q);
        Task<TenantResponseDto?> GetByIdAsync(int id);
        Task<TenantResponseDto> CreateAsync(TenantCreateDto dto);
        Task<TenantResponseDto?> UpdateAsync(int id, TenantUpdateDto dto);
        Task<bool> DeactivateAsync(int id);
    }
}
