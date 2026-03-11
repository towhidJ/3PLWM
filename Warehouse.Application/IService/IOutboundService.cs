using System;
using System.Collections.Generic;
using System.Text;
using Warehouse.Application.DTOs;

namespace Warehouse.Application.IService
{
    public interface IOutboundService
    {
        Task<PickListResponseDto> CreateOrderAndGeneratePickListAsync(OutboundOrderCreateDto dto, string createdBy);
        Task<PickListResponseDto?> GetPickListAsync(int orderId);
        Task<string> ConfirmPickingAsync(int orderId);
    }
}
