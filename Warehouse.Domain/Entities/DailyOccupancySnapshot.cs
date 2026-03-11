using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;

namespace Warehouse.Domain.Entities
{
    public class DailyOccupancySnapshot
    {
        [Key] public int SnapshotID { get; set; }
        public DateOnly SnapshotDate { get; set; }
        public int TenantID { get; set; }
        public int LocationID { get; set; }
        [Column(TypeName = "decimal(10,2)")] public decimal OccupiedSqFt { get; set; }
        [Column(TypeName = "decimal(18,2)")] public decimal StorageCharge { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [ForeignKey("TenantID")] public Tenant? Tenant { get; set; }
        [ForeignKey("LocationID")] public Location? Location { get; set; }
    }
}
