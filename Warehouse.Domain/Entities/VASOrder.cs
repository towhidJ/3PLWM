using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;

namespace Warehouse.Domain.Entities
{
    public class VASOrder
    {
        [Key] public int VASOrderID { get; set; }
        public int TenantID { get; set; }
        public int? RelatedOrderID { get; set; }
        [MaxLength(50)] public string ServiceType { get; set; } = ""; // Repackaging|Labeling|QC|Kitting
        [MaxLength(300)] public string? Description { get; set; }
        public int Quantity { get; set; }
        [Column(TypeName = "decimal(18,2)")] public decimal UnitRate { get; set; }
        public decimal TotalCharge => Quantity * UnitRate;
        [MaxLength(20)] public string Status { get; set; } = "Pending";
        public DateTime? CompletedDate { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [ForeignKey("TenantID")] public Tenant? Tenant { get; set; }
    }
}
