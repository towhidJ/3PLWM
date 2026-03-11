using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;

namespace Warehouse.Domain.Entities
{
    public class StockTransaction
    {
        [Key] public int TransactionID { get; set; }
        public int TenantID { get; set; }
        public int ItemID { get; set; }
        public int LocationID { get; set; }
        [Required, MaxLength(10)] public string Type { get; set; } = ""; // IN|OUT|TRANSFER|ADJUST
        public int Quantity { get; set; }
        [MaxLength(50)] public string? BatchNo { get; set; }
        public DateOnly? ExpiryDate { get; set; }
        [MaxLength(100)] public string? ReferenceNo { get; set; }
        public int? InboundOrderID { get; set; }
        public int? OutboundOrderID { get; set; }
        [MaxLength(300)] public string? Notes { get; set; }
        [MaxLength(100)] public string? CreatedBy { get; set; }
        public DateTime TransactionDate { get; set; } = DateTime.UtcNow;

        [ForeignKey("TenantID")] public Tenant? Tenant { get; set; }
        [ForeignKey("ItemID")] public ItemMaster? Item { get; set; }
        [ForeignKey("LocationID")] public Location? Location { get; set; }
    }
}
