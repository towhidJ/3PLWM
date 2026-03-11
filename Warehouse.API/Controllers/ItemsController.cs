using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Warehouse.Application.DTOs;
using Warehouse.Application.IService;

namespace Warehouse.API.Controllers
{
    [Route("api/items")]
    public class ItemsController : BaseController
    {
        private readonly IItemService _svc;
        public ItemsController(IItemService svc) => _svc = svc;

        [HttpGet]
        public async Task<IActionResult> GetAll(
            [FromQuery] int tenantID, [FromQuery] QueryParams q)
        {
            if (!IsAdmin && CurrentTenantID != tenantID) return Forbid();
            return Ok(await _svc.GetByTenantAsync(tenantID, q));
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var item = await _svc.GetByIdAsync(id);
            return item == null ? NotFound() : Ok(item);
        }

        [HttpPost]
        [Authorize(Roles = "SuperAdmin,WarehouseManager")]
        public async Task<IActionResult> Create([FromBody] ItemCreateDto dto)
        {
            var item = await _svc.CreateAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = item.ItemID }, item);
        }

        [HttpGet("by-barcode/{barcode}")]
        [Authorize(Roles = "SuperAdmin,WarehouseManager,Worker")]
        public async Task<IActionResult> GetByBarcode(string barcode)
        {
            var item = await _svc.GetByBarcodeAsync(barcode);
            return item == null ? NotFound() : Ok(item);
        }
    }
}
