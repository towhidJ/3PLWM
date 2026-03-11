using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;

namespace Warehouse.Domain.Entities
{
    public class User
    {
        [Key] public int UserID { get; set; }
        public int? TenantID { get; set; }   // null = admin
        [Required, MaxLength(50)] public string Username { get; set; } = "";
        [Required, MaxLength(255)] public string PasswordHash { get; set; } = "";
        [MaxLength(100)] public string? FullName { get; set; }
        [MaxLength(100)] public string? Email { get; set; }
        [MaxLength(30)] public string Role { get; set; } = "TenantUser";
        // SuperAdmin|WarehouseManager|Worker|TenantUser
        public bool IsActive { get; set; } = true;
        public DateTime? LastLogin { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [ForeignKey("TenantID")] public Tenant? Tenant { get; set; }
    }
}
