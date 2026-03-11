using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Warehouse.Application.DTOs;
using Warehouse.Application.IService;

namespace Warehouse.API.Controllers
{
    [Route("api/locations")]
    [Authorize(Roles = "SuperAdmin,WarehouseManager,Worker")]
    public class LocationController : BaseController
    {
        private readonly ILocationService _svc;
        public LocationController(ILocationService svc) => _svc = svc;

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] string? zoneCode, [FromQuery] bool? onlyEmpty)
            => Ok(await _svc.GetAllAsync(zoneCode, onlyEmpty));

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var loc = await _svc.GetByIdAsync(id);
            return loc == null ? NotFound() : Ok(loc);
        }

        [HttpPost]
        [Authorize(Roles = "SuperAdmin,WarehouseManager")]
        public async Task<IActionResult> Create([FromBody] LocationCreateDto dto)
        {
            try
            {
                var loc = await _svc.CreateAsync(dto);
                return CreatedAtAction(nameof(GetById), new { id = loc.LocationID }, loc);
            }
            catch (InvalidOperationException ex)
            { return BadRequest(new { message = ex.Message }); }
        }

        [HttpGet("suggest")]
        public async Task<IActionResult> Suggest(
            [FromQuery] int itemID, [FromQuery] int tenantID,
            [FromServices] IInboundService inSvc)
            => Ok(await inSvc.GetSuggestionsAsync(itemID, tenantID));

        [HttpGet("zones")]
        public async Task<IActionResult> ZoneStats([FromServices] ILocationService locSvc)
            => Ok(await locSvc.GetZoneUtilizationAsync());
    }
}
