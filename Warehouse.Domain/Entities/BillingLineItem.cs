using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;

namespace Warehouse.Domain.Entities
{
    public class BillingLineItem
    {
        [Key] public int LineID { get; set; }
        public int BillID { get; set; }
        [MaxLength(50)] public string ChargeType { get; set; } = "";
        [MaxLength(300)] public string? Description { get; set; }
        [Column(TypeName = "decimal(18,4)")] public decimal Quantity { get; set; }
        [Column(TypeName = "decimal(18,2)")] public decimal UnitRate { get; set; }
        [Column(TypeName = "decimal(18,2)")] public decimal Amount { get; set; }
        public DateOnly? ReferenceDate { get; set; }

        [ForeignKey("BillID")] public Billing? Billing { get; set; }
    }

}
