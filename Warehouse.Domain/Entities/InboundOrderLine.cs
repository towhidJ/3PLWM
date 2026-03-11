using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;

namespace Warehouse.Domain.Entities
{
    public class InboundOrderLine
    {
        [Key] public int LineID { get; set; }
        public int InboundOrderID { get; set; }
        public int ItemID { get; set; }
        public int ExpectedQty { get; set; }
        public int ReceivedQty { get; set; } = 0;
        public int? SuggestedLocationID { get; set; }
        public int? ActualLocationID { get; set; }
        [MaxLength(50)] public string? BatchNo { get; set; }
        public DateOnly? ExpiryDate { get; set; }
        [MaxLength(20)] public string QCStatus { get; set; } = "Pending";
        [MaxLength(200)] public string? Notes { get; set; }

        [ForeignKey("InboundOrderID")] public InboundOrder? InboundOrder { get; set; }
        [ForeignKey("ItemID")] public ItemMaster? Item { get; set; }
        [ForeignKey("SuggestedLocationID")] public Location? SuggestedLocation { get; set; }
        [ForeignKey("ActualLocationID")] public Location? ActualLocation { get; set; }
    }

}
