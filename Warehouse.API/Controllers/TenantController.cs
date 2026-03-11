using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Warehouse.Application.DTOs;
using Warehouse.Application.IService;

namespace Warehouse.API.Controllers
{
    [Route("api/tenants")]
    public class TenantController : BaseController
    {
        private readonly ITenantService _svc;
        public TenantController(ITenantService svc) => _svc = svc;

        /// <summary>Get all tenants (paginated)</summary>
        [HttpGet]
        [Authorize(Roles = "SuperAdmin,WarehouseManager")]
        public async Task<IActionResult> GetAll([FromQuery] QueryParams q)
            => Ok(await _svc.GetAllAsync(q));

        /// <summary>Get single tenant</summary>
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            // Tenant users can only see their own data
            if (!IsAdmin && CurrentTenantID != id)
                return Forbid();
            var t = await _svc.GetByIdAsync(id);
            return t == null ? NotFound() : Ok(t);
        }

        /// <summary>Create new tenant</summary>
        [HttpPost]
        [Authorize(Roles = "SuperAdmin")]
        public async Task<IActionResult> Create([FromBody] TenantCreateDto dto)
        {
            try
            {
                var t = await _svc.CreateAsync(dto);
                return CreatedAtAction(nameof(GetById), new { id = t.TenantID }, t);
            }
            catch (InvalidOperationException ex)
            { return BadRequest(new { message = ex.Message }); }
        }

        /// <summary>Update tenant</summary>
        [HttpPut("{id}")]
        [Authorize(Roles = "SuperAdmin,WarehouseManager")]
        public async Task<IActionResult> Update(int id, [FromBody] TenantUpdateDto dto)
        {
            var t = await _svc.UpdateAsync(id, dto);
            return t == null ? NotFound() : Ok(t);
        }

        /// <summary>Deactivate tenant</summary>
        [HttpDelete("{id}")]
        [Authorize(Roles = "SuperAdmin")]
        public async Task<IActionResult> Deactivate(int id)
        {
            var ok = await _svc.DeactivateAsync(id);
            return ok ? NoContent() : NotFound();
        }

        /// <summary>Tenant portal dashboard</summary>
        [HttpGet("{id}/dashboard")]
        public async Task<IActionResult> TenantDashboard(
            int id, [FromServices] IDashboardService dashSvc)
        {
            if (!IsAdmin && CurrentTenantID != id) return Forbid();
            return Ok(await dashSvc.GetTenantDashboardAsync(id));
        }

        /// <summary>Get all users assigned to a specific tenant</summary>
        [HttpGet("{id}/users")]
        [Authorize(Roles = "SuperAdmin,WarehouseManager")]
        public async Task<IActionResult> GetTenantUsers(
            int id, [FromServices] IAuthService authSvc)
        {
            if (!IsAdmin && CurrentTenantID != id) return Forbid();
            var users = await authSvc.GetUsersByTenantAsync(id);
            return Ok(users);
        }

        /// <summary>Get all users with their tenant information</summary>
        [HttpGet("~/api/users")]
        [Authorize(Roles = "SuperAdmin,WarehouseManager")]
        public async Task<IActionResult> GetAllUsers(
            [FromServices] IAuthService authSvc, [FromQuery] QueryParams q)
        {
            var users = await authSvc.GetAllUsersAsync(q);
            return Ok(users);
        }

        /// <summary>Assign or reassign user to tenant</summary>
        [HttpPut("~/api/users/{userId}/assign-tenant")]
        [Authorize(Roles = "SuperAdmin")]
        public async Task<IActionResult> AssignUserToTenant(
            int userId, [FromBody] AssignTenantDto dto, [FromServices] IAuthService authSvc)
        {
            try
            {
                var user = await authSvc.AssignTenantAsync(userId, dto.TenantID);
                return Ok(new { message = "User assigned to tenant successfully", user });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }
    }
}
