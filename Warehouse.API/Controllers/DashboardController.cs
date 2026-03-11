using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Warehouse.Application.IService;

namespace Warehouse.API.Controllers
{
    [Route("api/dashboard")]
    public class DashboardController : BaseController
    {
        private readonly IDashboardService _svc;
        public DashboardController(IDashboardService svc) => _svc = svc;

        /// <summary>Admin summary dashboard</summary>
        [HttpGet("admin")]
        [Authorize(Roles = "SuperAdmin,WarehouseManager")]
        public async Task<IActionResult> AdminDashboard()
            => Ok(await _svc.GetAdminDashboardAsync());

        /// <summary>Tenant portal dashboard</summary>
        [HttpGet("tenant/{tenantID}")]
        public async Task<IActionResult> TenantDashboard(int tenantID)
        {
            if (!IsAdmin && CurrentTenantID != tenantID) return Forbid();
            return Ok(await _svc.GetTenantDashboardAsync(tenantID));
        }
    }
}
