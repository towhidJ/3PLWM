using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;

namespace Warehouse.Domain.Entities
{
    public class RentalLog
    {
        [Key] public int LogID { get; set; }
        public int TenantID { get; set; }
        public int LocationID { get; set; }
        public DateTime StartDate { get; set; } = DateTime.UtcNow;
        public DateTime? EndDate { get; set; }
        [Column(TypeName = "decimal(18,2)")] public decimal DailyRateAtTime { get; set; }
        [MaxLength(20)] public string BillingType { get; set; } = "Daily"; // Fixed|Daily|SqFt

        [ForeignKey("TenantID")] public Tenant? Tenant { get; set; }
        [ForeignKey("LocationID")] public Location? Location { get; set; }
    }
}
