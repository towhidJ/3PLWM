using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;

namespace Warehouse.Domain.Entities
{
    public class Category
    {
        [Key] public int CategoryID { get; set; }
        [Required, MaxLength(100)] public string CategoryName { get; set; } = "";
        [MaxLength(500)] public string? Description { get; set; }
        public int? ParentCategoryID { get; set; }
        public bool IsActive { get; set; } = true;
        [ForeignKey("ParentCategoryID")] public Category? ParentCategory { get; set; }
        public ICollection<ItemMaster> Items { get; set; } = new List<ItemMaster>();
    }
}
