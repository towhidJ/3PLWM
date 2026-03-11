using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;

namespace Warehouse.Domain.Entities
{
    public class Inventory
    {
        [Key] public int InventoryID { get; set; }
        public int TenantID { get; set; }
        public int ItemID { get; set; }
        public int LocationID { get; set; }
        [MaxLength(50)] public string? BatchNo { get; set; }
        public DateOnly? ExpiryDate { get; set; }
        public DateOnly? MfgDate { get; set; }
        public int Quantity { get; set; } = 0;
        public int ReservedQty { get; set; } = 0;
        public int AvailableQty => Quantity - ReservedQty;  // computed in memory
        [Column(TypeName = "decimal(18,2)")] public decimal UnitCost { get; set; } = 0;
        public DateTime LastUpdated { get; set; } = DateTime.UtcNow;

        [ForeignKey("TenantID")] public Tenant? Tenant { get; set; }
        [ForeignKey("ItemID")] public ItemMaster? Item { get; set; }
        [ForeignKey("LocationID")] public Location? Location { get; set; }
    }

}
