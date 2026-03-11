using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Warehouse.Application.DTOs;
using Warehouse.Application.IService;

namespace Warehouse.API.Controllers
{
    [Route("api/inventory")]
    public class InventoryController : BaseController
    {
        private readonly IInventoryService _svc;
        public InventoryController(IInventoryService svc) => _svc = svc;

        /// <summary>Get all inventory for a tenant</summary>
        [HttpGet("tenant/{tenantID}")]
        public async Task<IActionResult> GetByTenant(int tenantID, [FromQuery] QueryParams q)
        {
            if (!IsAdmin && CurrentTenantID != tenantID) return Forbid();
            return Ok(await _svc.GetByTenantAsync(tenantID, q));
        }

        /// <summary>Get stock for a specific item</summary>
        [HttpGet("item/{itemID}")]
        public async Task<IActionResult> GetByItem(int itemID, [FromQuery] int tenantID)
        {
            if (!IsAdmin && CurrentTenantID != tenantID) return Forbid();
            return Ok(await _svc.GetByItemAsync(itemID, tenantID));
        }

        /// <summary>Get expiry alerts</summary>
        [HttpGet("expiry-alerts")]
        public async Task<IActionResult> ExpiryAlerts([FromQuery] int daysAhead = 30)
            => Ok(await _svc.GetExpiryAlertsAsync(daysAhead));

        /// <summary>Manual stock adjustment</summary>
        [HttpPost("adjust")]
        [Authorize(Roles = "SuperAdmin,WarehouseManager")]
        public async Task<IActionResult> Adjust([FromBody] StockAdjustDto dto)
        {
            await _svc.AdjustStockAsync(dto, CurrentUsername);
            return Ok(new { message = "Stock adjusted" });
        }
    }
}
