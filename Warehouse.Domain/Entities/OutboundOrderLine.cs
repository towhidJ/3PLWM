using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;

namespace Warehouse.Domain.Entities
{
    public class OutboundOrderLine
    {
        [Key] public int LineID { get; set; }
        public int OutboundOrderID { get; set; }
        public int ItemID { get; set; }
        public int RequestedQty { get; set; }
        public int PickedQty { get; set; } = 0;
        public int? PickLocationID { get; set; }
        [MaxLength(50)] public string? BatchNo { get; set; }
        [MaxLength(20)] public string Status { get; set; } = "Pending";
        [MaxLength(200)] public string? Notes { get; set; }

        [ForeignKey("OutboundOrderID")] public OutboundOrder? OutboundOrder { get; set; }
        [ForeignKey("ItemID")] public ItemMaster? Item { get; set; }
        [ForeignKey("PickLocationID")] public Location? PickLocation { get; set; }
    }
}
