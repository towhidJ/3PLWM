using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;

namespace Warehouse.Domain.Entities
{
    public class OutboundOrder
    {
        [Key] public int OutboundOrderID { get; set; }
        public int TenantID { get; set; }
        [Required, MaxLength(50)] public string OrderNo { get; set; } = "";
        [MaxLength(200)] public string? CustomerName { get; set; }
        [MaxLength(500)] public string? DeliveryAddress { get; set; }
        public DateTime RequestDate { get; set; } = DateTime.UtcNow;
        public DateOnly? ScheduledDate { get; set; }
        public DateTime? DispatchedDate { get; set; }
        [MaxLength(30)] public string Status { get; set; } = "Pending";
        [Column(TypeName = "decimal(18,2)")] public decimal OutboundCharge { get; set; } = 0;
        [MaxLength(100)] public string? DeliveryNote { get; set; }
        [MaxLength(500)] public string? Notes { get; set; }
        [MaxLength(100)] public string? CreatedBy { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [ForeignKey("TenantID")] public Tenant? Tenant { get; set; }
        public ICollection<OutboundOrderLine> Lines { get; set; } = new List<OutboundOrderLine>();
    }
}
