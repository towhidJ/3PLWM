using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace Warehouse.Domain.Entities
{
    public class AuditLog
    {
        [Key] public int AuditID { get; set; }
        public int? UserID { get; set; }
        public int? TenantID { get; set; }
        [MaxLength(100)] public string? TableName { get; set; }
        public int? RecordID { get; set; }
        [MaxLength(20)] public string? Action { get; set; } // INSERT|UPDATE|DELETE
        public string? OldValues { get; set; }
        public string? NewValues { get; set; }
        [MaxLength(50)] public string? IPAddress { get; set; }
        public DateTime ActionDate { get; set; } = DateTime.UtcNow;
    }
}
