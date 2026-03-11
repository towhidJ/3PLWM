using System;
using System.Collections.Generic;
using System.Text;
using Warehouse.Application.DTOs;

namespace Warehouse.Application.IService
{
    public interface IItemService
    {
        Task<PagedResult<ItemResponseDto>> GetByTenantAsync(int tenantID, QueryParams q);
        Task<ItemResponseDto?> GetByIdAsync(int id);
        Task<ItemResponseDto> CreateAsync(ItemCreateDto dto);
        Task<ItemResponseDto?> GetByBarcodeAsync(string barcode);
    }
}
