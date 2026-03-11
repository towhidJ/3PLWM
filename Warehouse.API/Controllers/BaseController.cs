using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Warehouse.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class BaseController : ControllerBase
    {
        protected int CurrentUserID =>
          int.TryParse(User.FindFirst("uid")?.Value, out var id) ? id : 0;
        protected int? CurrentTenantID =>
            int.TryParse(User.FindFirst("tid")?.Value, out var id) ? id : null;
        protected string CurrentUsername =>
            User.FindFirst("sub")?.Value ?? "system";
        protected bool IsAdmin => User.IsInRole("SuperAdmin") || User.IsInRole("WarehouseManager");
    }
}
