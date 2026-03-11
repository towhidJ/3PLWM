using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;

namespace Warehouse.Domain.Entities
{
    public class ItemMaster
    {
        [Key] public int ItemID { get; set; }
        public int CategoryID { get; set; }
        [Required, MaxLength(200)] public string ItemName { get; set; } = "";
        [MaxLength(50)] public string? SKU { get; set; }
        [MaxLength(50)] public string? Barcode { get; set; }
        [MaxLength(500)] public string? Description { get; set; }
        [Column(TypeName = "decimal(10,3)")] public decimal? Weight_KG { get; set; }
        [Column(TypeName = "decimal(10,2)")] public decimal? Length_CM { get; set; }
        [Column(TypeName = "decimal(10,2)")] public decimal? Width_CM { get; set; }
        [Column(TypeName = "decimal(10,2)")] public decimal? Height_CM { get; set; }
        [MaxLength(20)] public string UOM { get; set; } = "PCS";
        public int ReorderLevel { get; set; } = 0;
        public bool ExpiryTracking { get; set; } = false;
        public bool BatchTracking { get; set; } = false;
        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        [MaxLength(100)] public string? CreatedBy { get; set; }  // Track who added this item

        [ForeignKey("CategoryID")] public Category? Category { get; set; }
        public ICollection<Inventory> Inventories { get; set; } = new List<Inventory>();
        public ICollection<StockTransaction> Transactions { get; set; } = new List<StockTransaction>();
    }
}
