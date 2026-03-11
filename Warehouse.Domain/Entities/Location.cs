using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;

namespace Warehouse.Domain.Entities
{
    public class Location
    {
        [Key] public int LocationID { get; set; }
        public int ZoneID { get; set; }
        public int TypeID { get; set; }
        public int? ParentLocationID { get; set; }  // Rack → Tak hierarchy
        [Required, MaxLength(50)] public string LocationCode { get; set; } = ""; // ZA-A01-R05-T03
        [MaxLength(10)] public string? AisleNo { get; set; }
        [MaxLength(10)] public string? RackNo { get; set; }
        [MaxLength(10)] public string? TakNo { get; set; }
        [Column(TypeName = "decimal(10,2)")] public decimal TotalSqFt { get; set; }
        [Column(TypeName = "decimal(10,2)")] public decimal? MaxWeightKG { get; set; }
        public bool IsOccupied { get; set; } = false;
        public int? CurrentTenantID { get; set; }
        public DateTime? AllocationDate { get; set; }
        [MaxLength(300)] public string? Notes { get; set; }
        public bool IsActive { get; set; } = true;

        // Navigation
        [ForeignKey("ZoneID")] public Zone? Zone { get; set; }
        [ForeignKey("TypeID")] public LocationType? LocationType { get; set; }
        [ForeignKey("CurrentTenantID")] public Tenant? CurrentTenant { get; set; }
        [ForeignKey("ParentLocationID")] public Location? ParentLocation { get; set; }
        public ICollection<Location> ChildLocations { get; set; } = new List<Location>();
        public ICollection<Inventory> Inventories { get; set; } = new List<Inventory>();
    }
}
