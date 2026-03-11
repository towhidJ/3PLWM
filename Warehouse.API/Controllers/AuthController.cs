using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Warehouse.Application.DTOs;
using Warehouse.Application.IService;

namespace Warehouse.API.Controllers
{
    [AllowAnonymous]
    [Route("api/auth")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _auth;
        public AuthController(IAuthService auth) => _auth = auth;

        /// <summary>Login → returns JWT token</summary>
        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest req)
        {
            var result = await _auth.LoginAsync(req);
            if (result == null) return Unauthorized(new { message = "Invalid credentials" });
            return Ok(result);
        }

        /// <summary>Register new user (Admin only in production)</summary>
        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterUserRequest req)
        {
            try
            {
                var user = await _auth.RegisterAsync(req);
                return Ok(new { message = "User created", userID = user });
            }
            catch (InvalidOperationException ex)
            { return BadRequest(new { message = ex.Message }); }
        }

        [HttpPost("refresh")]
        public async Task<IActionResult> Refresh([FromBody] string refreshToken)
        {
            var result = await _auth.RefreshTokenAsync(refreshToken);
            return result == null ? Unauthorized() : Ok(result);
        }
    }
}
