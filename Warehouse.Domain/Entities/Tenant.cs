using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;

namespace Warehouse.Domain.Entities
{
    public class Tenant
    {
        [Key] public int TenantID { get; set; }
        [Required, MaxLength(200)] public string TenantName { get; set; } = "";
        [MaxLength(100)] public string? ContactPerson { get; set; }
        [MaxLength(100)] public string? ContactEmail { get; set; }
        [MaxLength(20)] public string? ContactPhone { get; set; }
        [MaxLength(500)] public string? Address { get; set; }
        [MaxLength(20)] public string BillingCycle { get; set; } = "Monthly"; // Daily|Monthly|Fixed
        [Column(TypeName = "decimal(18,2)")] public decimal FixedTakRate { get; set; } = 500;
        [Column(TypeName = "decimal(18,2)")] public decimal DailyTakRate { get; set; } = 20;
        [Column(TypeName = "decimal(18,2)")] public decimal SqFtRate { get; set; } = 5;
        [Column(TypeName = "decimal(18,2)")] public decimal InboundRate { get; set; } = 50;
        [Column(TypeName = "decimal(18,2)")] public decimal OutboundRate { get; set; } = 30;
        [Column(TypeName = "decimal(18,2)")] public decimal VASRate { get; set; } = 0;
        [Column(TypeName = "decimal(18,2)")] public decimal CreditLimit { get; set; } = 50000;
        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        // Navigation
        public ICollection<Location> Locations { get; set; } = new List<Location>();
        public ICollection<Inventory> Inventories { get; set; } = new List<Inventory>();
        public ICollection<InboundOrder> InboundOrders { get; set; } = new List<InboundOrder>();
        public ICollection<OutboundOrder> OutboundOrders { get; set; } = new List<OutboundOrder>();
        public ICollection<Billing> Billings { get; set; } = new List<Billing>();
        public ICollection<User> Users { get; set; } = new List<User>();
    }




}
