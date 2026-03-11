using System;
using System.Collections.Generic;
using System.Text;
using Warehouse.Application.DTOs;

namespace Warehouse.Application.IService
{
    public interface IInboundService
    {
        Task<InboundOrderResponseDto> CreateOrderAsync(InboundOrderCreateDto dto, string createdBy);
        Task<InboundOrderResponseDto?> GetOrderAsync(int id);
        Task<int?> GetOrderTenantIdAsync(int orderId);
        Task<PagedResult<InboundOrderResponseDto>> GetByTenantAsync(int tenantID, QueryParams q, string? status = null);
        Task<InboundOrderResponseDto> ProcessScanAsync(int orderId, InboundScanDto dto);
        Task<InboundOrderResponseDto> CompleteOrderAsync(int orderId);
        Task<List<LocationSuggestionDto>> GetSuggestionsAsync(int itemID, int tenantID);
    }
}
