using System;
using System.Collections.Generic;
using System.Text;
using Warehouse.Application.DTOs;

namespace Warehouse.Application.IService
{
    public interface IAuthService
    {
        Task<LoginResponse?> LoginAsync(LoginRequest req);
        Task<int> RegisterAsync(RegisterUserRequest req);
        Task<LoginResponse?> RefreshTokenAsync(string refreshToken);
        Task<List<UserResponseDto>> GetUsersByTenantAsync(int tenantId);
        Task<PagedResult<UserResponseDto>> GetAllUsersAsync(QueryParams q);
        Task<UserResponseDto> AssignTenantAsync(int userId, int? tenantId);
    }
}
