using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;

namespace Warehouse.Domain.Entities
{
    public class Billing
    {
        [Key] public int BillID { get; set; }
        public int TenantID { get; set; }
        public int BillingMonth { get; set; }
        public int BillingYear { get; set; }
        public DateTime BillDate { get; set; } = DateTime.UtcNow;
        public DateTime DueDate { get; set; }
        [Column(TypeName = "decimal(18,2)")] public decimal StorageTotal { get; set; }
        [Column(TypeName = "decimal(18,2)")] public decimal InboundTotal { get; set; }
        [Column(TypeName = "decimal(18,2)")] public decimal OutboundTotal { get; set; }
        [Column(TypeName = "decimal(18,2)")] public decimal VASTotal { get; set; }
        [Column(TypeName = "decimal(18,2)")] public decimal Discount { get; set; }
        [Column(TypeName = "decimal(5,2)")] public decimal TaxPercent { get; set; } = 15;
        [Column(TypeName = "decimal(18,2)")] public decimal TaxAmount { get; set; }
        [Column(TypeName = "decimal(18,2)")] public decimal PaidAmount { get; set; }
        public decimal GrandTotal => StorageTotal + InboundTotal + OutboundTotal + VASTotal - Discount + TaxAmount;
        [MaxLength(20)] public string Status { get; set; } = "Unpaid";
        [MaxLength(500)] public string? Notes { get; set; }
        public bool SentToEmail { get; set; } = false;
        public DateTime? SentAt { get; set; }

        [ForeignKey("TenantID")] public Tenant? Tenant { get; set; }
        public ICollection<BillingLineItem> LineItems { get; set; } = new List<BillingLineItem>();
    }
}
