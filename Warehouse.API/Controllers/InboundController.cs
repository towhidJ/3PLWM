using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Warehouse.Application.DTOs;
using Warehouse.Application.IService;

namespace Warehouse.API.Controllers
{
    [Route("api/inbound")]
    [Authorize]
    public class InboundController : BaseController
    {
        private readonly IInboundService _svc;
        public InboundController(IInboundService svc) => _svc = svc;

        /// <summary>Create inbound order (ASN)</summary>
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] InboundOrderCreateDto dto)
        {
            if (!IsAdmin && CurrentTenantID != dto.TenantID) return Forbid();
            var order = await _svc.CreateOrderAsync(dto, CurrentUsername);
            return CreatedAtAction(nameof(GetById), new { id = order.InboundOrderID }, order);
        }

        /// <summary>Get inbound order with lines</summary>
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var orderTenantId = await _svc.GetOrderTenantIdAsync(id);
            if (orderTenantId == null) return NotFound();
            if (!IsAdmin && CurrentTenantID != orderTenantId) return Forbid();

            var o = await _svc.GetOrderAsync(id);
            return o == null ? NotFound() : Ok(o);
        }

        /// <summary>Get orders by tenant</summary>
        [HttpGet("tenant/{tenantID}")]
        public async Task<IActionResult> GetByTenant(
            int tenantID, [FromQuery] QueryParams q, [FromQuery] string? status)
        {
            if (!IsAdmin && CurrentTenantID != tenantID) return Forbid();
            return Ok(await _svc.GetByTenantAsync(tenantID, q, status));
        }

        /// <summary>Worker scans barcode → put-away</summary>
        [HttpPost("{id}/scan")]
        [Authorize(Roles = "SuperAdmin,WarehouseManager,Worker")]
        public async Task<IActionResult> Scan(int id, [FromBody] InboundScanDto dto)
        {
            var orderTenantId = await _svc.GetOrderTenantIdAsync(id);
            if (orderTenantId == null) return NotFound();
            if (!IsAdmin && CurrentTenantID != orderTenantId) return Forbid();

            var order = await _svc.ProcessScanAsync(id, dto);
            return Ok(order);
        }

        /// <summary>Mark inbound order complete</summary>
        [HttpPost("{id}/complete")]
        [Authorize(Roles = "SuperAdmin,WarehouseManager")]
        public async Task<IActionResult> Complete(int id)
        {
            var orderTenantId = await _svc.GetOrderTenantIdAsync(id);
            if (orderTenantId == null) return NotFound();
            if (!IsAdmin && CurrentTenantID != orderTenantId) return Forbid();

            return Ok(await _svc.CompleteOrderAsync(id));
        }

        /// <summary>Get smart location suggestions for put-away</summary>
        [HttpGet("suggest-location")]
        public async Task<IActionResult> SuggestLocation(
            [FromQuery] int itemID, [FromQuery] int tenantID)
        {
            if (!IsAdmin && CurrentTenantID != tenantID) return Forbid();
            return Ok(await _svc.GetSuggestionsAsync(itemID, tenantID));
        }
    }
}
