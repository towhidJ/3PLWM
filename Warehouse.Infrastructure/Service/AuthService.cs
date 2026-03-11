using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Warehouse.Application.DTOs;
using Warehouse.Application.IService;
using Warehouse.Domain.Entities;
using Warehouse.Infrastructure.Data;

namespace Warehouse.Infrastructure.Service
{
    public class AuthService : IAuthService
    {
        private readonly WmsDbContext _db;
        private readonly IConfiguration _cfg;

        public AuthService(WmsDbContext db, IConfiguration cfg)
        { _db = db; _cfg = cfg; }

        public async Task<LoginResponse?> LoginAsync(LoginRequest req)
        {
            var user = await _db.Users
                .Include(u => u.Tenant)
                .FirstOrDefaultAsync(u => u.Username == req.Username && u.IsActive);

            if (user == null || !BCrypt.Net.BCrypt.Verify(req.Password, user.PasswordHash))
                return null;

            user.LastLogin = DateTime.UtcNow;
            await _db.SaveChangesAsync();

            return new LoginResponse(
                GenerateJwt(user), user.Role,
                user.TenantID, user.FullName ?? user.Username);
        }

        public async Task<int> RegisterAsync(RegisterUserRequest req)
        {
            if (await _db.Users.AnyAsync(u => u.Username == req.Username))
                throw new InvalidOperationException("Username already exists");

            var user = new User
            {
                Username = req.Username,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.Password),
                FullName = req.FullName,
                Email = req.Email,
                Role = req.Role,
                TenantID = req.TenantID
            };
            _db.Users.Add(user);
            await _db.SaveChangesAsync();
            return user.UserID;
        }

        public Task<LoginResponse?> RefreshTokenAsync(string refreshToken)
        {
            // Implement refresh token logic if needed
            return Task.FromResult<LoginResponse?>(null);
        }

        public async Task<List<UserResponseDto>> GetUsersByTenantAsync(int tenantId)
        {
            var users = await _db.Users
                .Include(u => u.Tenant)
                .Where(u => u.TenantID == tenantId)
                .Select(u => new UserResponseDto(
                    u.UserID, u.Username, u.FullName, u.Email,
                    u.Role, u.TenantID, u.Tenant != null ? u.Tenant.TenantName : null,
                    u.IsActive, u.LastLogin
                ))
                .ToListAsync();

            return users;
        }

        public async Task<PagedResult<UserResponseDto>> GetAllUsersAsync(QueryParams q)
        {
            var query = _db.Users.Include(u => u.Tenant).AsQueryable();

            if (!string.IsNullOrEmpty(q.Search))
                query = query.Where(u =>
                    u.Username.Contains(q.Search) ||
                    (u.FullName != null && u.FullName.Contains(q.Search)) ||
                    (u.Email != null && u.Email.Contains(q.Search)));

            var total = await query.CountAsync();

            var users = await query
                .OrderByDescending(u => u.CreatedAt)
                .Skip((q.Page - 1) * q.PageSize)
                .Take(q.PageSize)
                .Select(u => new UserResponseDto(
                    u.UserID, u.Username, u.FullName, u.Email,
                    u.Role, u.TenantID, u.Tenant != null ? u.Tenant.TenantName : null,
                    u.IsActive, u.LastLogin
                ))
                .ToListAsync();

            return new PagedResult<UserResponseDto>(
                users, total, q.Page, q.PageSize,
                (int)Math.Ceiling(total / (double)q.PageSize));
        }

        public async Task<UserResponseDto> AssignTenantAsync(int userId, int? tenantId)
        {
            var user = await _db.Users.FindAsync(userId);
            if (user == null)
                throw new InvalidOperationException("User not found");

            if (tenantId.HasValue)
            {
                var tenant = await _db.Tenants.FindAsync(tenantId.Value);
                if (tenant == null)
                    throw new InvalidOperationException("Tenant not found");
            }

            user.TenantID = tenantId;
            await _db.SaveChangesAsync();

            var updatedUser = await _db.Users
                .Include(u => u.Tenant)
                .FirstAsync(u => u.UserID == userId);

            return new UserResponseDto(
                updatedUser.UserID, updatedUser.Username, updatedUser.FullName,
                updatedUser.Email, updatedUser.Role, updatedUser.TenantID,
                updatedUser.Tenant?.TenantName, updatedUser.IsActive, updatedUser.LastLogin
            );
        }

        private string GenerateJwt(User user)
        {
            var key = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(_cfg["Jwt:Key"] ?? "WMS3PLBangladesh-Warehouse-Management-System-2025-Secure-JWT-Key"));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, user.UserID.ToString()),
                new Claim(ClaimTypes.Role,    user.Role),
                new Claim("tid",              user.TenantID?.ToString() ?? ""),
                new Claim(ClaimTypes.Name,  user.FullName ?? user.Username),
            };

            var token = new JwtSecurityToken(
                issuer: _cfg["Jwt:Issuer"] ?? "WMS3PL",
                audience: _cfg["Jwt:Audience"] ?? "WMS3PLClient",
                claims: claims,
                expires: DateTime.UtcNow.AddHours(8),
                signingCredentials: creds
            );
            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }

}
