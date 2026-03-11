using System;
using System.Collections.Generic;
using System.Text;
using Warehouse.Application.DTOs;

namespace Warehouse.Application.IService
{
    public interface IDashboardService
    {
        Task<DashboardSummaryDto> GetAdminDashboardAsync();
        Task<TenantDashboardDto> GetTenantDashboardAsync(int tenantID);
    }

}
