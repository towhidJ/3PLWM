using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace Warehouse.Domain.Entities
{
    public class LocationType
    {
        [Key] public int TypeID { get; set; }
        [MaxLength(50)] public string TypeName { get; set; } = ""; // Rack|Tak/Shelf|Pallet|Open Space
        [MaxLength(20)] public string BillingUnit { get; set; } = "per_unit"; // per_unit|per_sqft

    }
}
