using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Warehouse.Application.DTOs;
using Warehouse.Application.IService;

namespace Warehouse.API.Controllers
{
    [Route("api/outbound")]
    public class OutboundController : BaseController
    {
        private readonly IOutboundService _svc;
        public OutboundController(IOutboundService svc) => _svc = svc;

        /// <summary>Create outbound order → auto-generates FIFO pick list</summary>
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] OutboundOrderCreateDto dto)
        {
            if (!IsAdmin && CurrentTenantID != dto.TenantID) return Forbid();
            var pickList = await _svc.CreateOrderAndGeneratePickListAsync(dto, CurrentUsername);
            return Created($"/api/outbound/{pickList.OutboundOrderID}", pickList);
        }

        /// <summary>Get pick list for order</summary>
        [HttpGet("{id}/picklist")]
        [Authorize(Roles = "SuperAdmin,WarehouseManager,Worker")]
        public async Task<IActionResult> GetPickList(int id)
        {
            var pl = await _svc.GetPickListAsync(id);
            return pl == null ? NotFound() : Ok(pl);
        }

        /// <summary>Worker confirms picking complete → stock deducted</summary>
        [HttpPost("{id}/confirm-picking")]
        [Authorize(Roles = "SuperAdmin,WarehouseManager,Worker")]
        public async Task<IActionResult> ConfirmPicking(int id)
        {
            var orderNo = await _svc.ConfirmPickingAsync(id);
            return Ok(new { message = $"Order {orderNo} dispatched successfully" });
        }
    }
}
