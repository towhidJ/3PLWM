using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;

namespace Warehouse.Domain.Entities
{
    public class InboundOrder
    {
        [Key] public int InboundOrderID { get; set; }
        public int TenantID { get; set; }
        [Required, MaxLength(50)] public string OrderNo { get; set; } = "";
        [MaxLength(200)] public string? SupplierName { get; set; }
        public DateOnly? ExpectedDate { get; set; }
        public DateTime? ReceivedDate { get; set; }
        [MaxLength(50)] public string? TruckNo { get; set; }
        [MaxLength(50)] public string? GatePassNo { get; set; }
        public int TotalItems { get; set; } = 0;
        [MaxLength(30)] public string Status { get; set; } = "Pending";
        [Column(TypeName = "decimal(18,2)")] public decimal InboundCharge { get; set; } = 0;
        [MaxLength(500)] public string? Notes { get; set; }
        [MaxLength(100)] public string? CreatedBy { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [ForeignKey("TenantID")] public Tenant? Tenant { get; set; }
        public ICollection<InboundOrderLine> Lines { get; set; } = new List<InboundOrderLine>();
    }
}
