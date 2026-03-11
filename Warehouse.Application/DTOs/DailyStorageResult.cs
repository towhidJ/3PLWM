using System;
using System.Collections.Generic;
using System.Text;

namespace Warehouse.Application.DTOs
{
    public record DailyStorageResult(
        DateTime Date, int TenantID, string TenantName,
        int OccupiedTaks, decimal OccupiedSqFt, decimal DailyCharge);
}
