using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;

namespace Warehouse.Domain.Entities
{
    public class Zone
    {
        [Key] public int ZoneID { get; set; }
        [Required, MaxLength(100)] public string ZoneName { get; set; } = "";
        [MaxLength(10), Required] public string ZoneCode { get; set; } = "";
        [MaxLength(300)] public string? Description { get; set; }
        [Column(TypeName = "decimal(10,2)")] public decimal TotalSqFt { get; set; }
        public bool IsActive { get; set; } = true;

        public ICollection<Location> Locations { get; set; } = new List<Location>();
    }
}
