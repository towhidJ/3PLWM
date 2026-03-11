using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Warehouse.Application.DTOs;
using Warehouse.Application.IService;

namespace Warehouse.API.Controllers
{
    [Route("api/billing")]
    [Authorize(Roles = "SuperAdmin,WarehouseManager")]
    public class BillingController : BaseController
    {
        private readonly IBillingService _svc;
        public BillingController(IBillingService svc) => _svc = svc;

        /// <summary>Generate bill for specific tenant & month</summary>
        [HttpPost("generate")]
        public async Task<IActionResult> Generate([FromBody] GenerateBillRequest req)
        {
            try
            {
                var bill = await _svc.GenerateBillAsync(req.TenantID, req.Month, req.Year);
                return Ok(bill);
            }
            catch (InvalidOperationException ex)
            { return BadRequest(new { message = ex.Message }); }
        }

        /// <summary>Generate bills for ALL tenants for a month</summary>
        [HttpPost("generate-all")]
        [Authorize(Roles = "SuperAdmin")]
        public async Task<IActionResult> GenerateAll([FromBody] GenerateAllBillsRequest req)
        {
            await _svc.GenerateAllBillsAsync(req.Month, req.Year);
            return Ok(new { message = $"Bills generated for {req.Month}/{req.Year}" });
        }

        /// <summary>Get specific bill with line items</summary>
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var b = await _svc.GetBillAsync(id);
            return b == null ? NotFound() : Ok(b);
        }

        /// <summary>Get all bills for a tenant</summary>
        [HttpGet("tenant/{tenantID}")]
        public async Task<IActionResult> GetByTenant(int tenantID)
            => Ok(await _svc.GetTenantBillsAsync(tenantID));

        /// <summary>Record payment against a bill</summary>
        [HttpPost("pay")]
        public async Task<IActionResult> RecordPayment([FromBody] PaymentDto dto)
        {
            try
            {
                var bill = await _svc.RecordPaymentAsync(dto);
                return Ok(bill);
            }
            catch (KeyNotFoundException ex)
            { return NotFound(new { message = ex.Message }); }
        }

        /// <summary>Manually trigger daily snapshot (usually runs via CRON)</summary>
        [HttpPost("snapshot")]
        [Authorize(Roles = "SuperAdmin")]
        public async Task<IActionResult> TakeSnapshot([FromQuery] DateTime? date)
        {
            var results = await _svc.TakeDailySnapshotAsync(date);
            return Ok(new { snapshotDate = date ?? DateTime.UtcNow, recordsCreated = results.Count, results });
        }
    }
}
