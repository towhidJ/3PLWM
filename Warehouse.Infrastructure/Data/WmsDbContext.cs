using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;
using Warehouse.Domain.Entities;

namespace Warehouse.Infrastructure.Data
{
    public class WmsDbContext : DbContext
    {
        public WmsDbContext(DbContextOptions<WmsDbContext> options) : base(options) { }

        // ── DbSets ──────────────────────────────────────────────
        public DbSet<Tenant> Tenants => Set<Tenant>();
        public DbSet<Zone> Zones => Set<Zone>();
        public DbSet<LocationType> LocationTypes => Set<LocationType>();
        public DbSet<Location> Locations => Set<Location>();
        public DbSet<Category> Categories => Set<Category>();
        public DbSet<ItemMaster> Items => Set<ItemMaster>();
        public DbSet<Inventory> Inventories => Set<Inventory>();
        public DbSet<StockTransaction> StockTransactions => Set<StockTransaction>();
        public DbSet<InboundOrder> InboundOrders => Set<InboundOrder>();
        public DbSet<InboundOrderLine> InboundOrderLines => Set<InboundOrderLine>();
        public DbSet<OutboundOrder> OutboundOrders => Set<OutboundOrder>();
        public DbSet<OutboundOrderLine> OutboundOrderLines => Set<OutboundOrderLine>();
        public DbSet<VASOrder> VASOrders => Set<VASOrder>();
        public DbSet<RentalLog> RentalLogs => Set<RentalLog>();
        public DbSet<DailyOccupancySnapshot> DailyOccupancySnapshots => Set<DailyOccupancySnapshot>();
        public DbSet<Billing> Billings => Set<Billing>();
        public DbSet<BillingLineItem> BillingLineItems => Set<BillingLineItem>();
        public DbSet<User> Users => Set<User>();
        public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

        protected override void OnModelCreating(ModelBuilder mb)
        {
            base.OnModelCreating(mb);

            // ── Tenant ──────────────────────────────────────────
            mb.Entity<Tenant>(e => {
                e.HasIndex(t => t.ContactEmail).IsUnique();
                e.Property(t => t.UpdatedAt).HasDefaultValueSql("GETUTCDATE()");
                e.Property(t => t.CreatedAt).HasDefaultValueSql("GETUTCDATE()");
            });

            // ── Zone ────────────────────────────────────────────
            mb.Entity<Zone>(e => {
                e.HasIndex(z => z.ZoneCode).IsUnique();
            });

            // ── Location ─────────────────────────────────────────
            mb.Entity<Location>(e => {
                e.HasIndex(l => l.LocationCode).IsUnique();
                e.HasOne(l => l.Zone)
                 .WithMany(z => z.Locations)
                 .HasForeignKey(l => l.ZoneID)
                 .OnDelete(DeleteBehavior.Restrict);
                e.HasOne(l => l.CurrentTenant)
                 .WithMany(t => t.Locations)
                 .HasForeignKey(l => l.CurrentTenantID)
                 .OnDelete(DeleteBehavior.SetNull);
                e.HasOne(l => l.ParentLocation)
                 .WithMany(l => l.ChildLocations)
                 .HasForeignKey(l => l.ParentLocationID)
                 .OnDelete(DeleteBehavior.Restrict);
            });

            // ── ItemMaster ──────────────────────────────────────
            mb.Entity<ItemMaster>(e => {
                e.HasIndex(i => i.SKU).IsUnique();
            });

            // ── Inventory (unique constraint) ───────────────────
            mb.Entity<Inventory>(e => {
                e.HasIndex(i => new { i.TenantID, i.ItemID, i.LocationID, i.BatchNo })
                 .IsUnique()
                 .HasFilter("[BatchNo] IS NOT NULL");
                e.HasOne(i => i.Tenant)
                 .WithMany(t => t.Inventories)
                 .HasForeignKey(i => i.TenantID)
                 .OnDelete(DeleteBehavior.Restrict);
                e.HasOne(i => i.Location)
                 .WithMany(l => l.Inventories)
                 .HasForeignKey(i => i.LocationID)
                 .OnDelete(DeleteBehavior.Restrict);
                // Ignore computed property in DB
                e.Ignore(i => i.AvailableQty);
            });

            // ── StockTransaction ────────────────────────────────
            mb.Entity<StockTransaction>(e => {
                e.HasOne(s => s.Tenant)
                 .WithMany()
                 .HasForeignKey(s => s.TenantID)
                 .OnDelete(DeleteBehavior.Restrict);
                e.HasOne(s => s.Location)
                 .WithMany()
                 .HasForeignKey(s => s.LocationID)
                 .OnDelete(DeleteBehavior.Restrict);
            });

            // ── InboundOrder ────────────────────────────────────
            mb.Entity<InboundOrder>(e => {
                e.HasIndex(o => o.OrderNo).IsUnique();
                e.HasOne(o => o.Tenant)
                 .WithMany(t => t.InboundOrders)
                 .HasForeignKey(o => o.TenantID)
                 .OnDelete(DeleteBehavior.Restrict);
            });
           ;

            mb.Entity<InboundOrderLine>(e => {
                e.HasOne(l => l.SuggestedLocation)
                 .WithMany()
                 .HasForeignKey(l => l.SuggestedLocationID)
                 .OnDelete(DeleteBehavior.SetNull);
                e.HasOne(l => l.ActualLocation)
                 .WithMany()
                 .HasForeignKey(l => l.ActualLocationID)
                 .OnDelete(DeleteBehavior.Restrict);
            });

            // ── OutboundOrder ───────────────────────────────────
            mb.Entity<OutboundOrder>(e => {
                e.HasIndex(o => o.OrderNo).IsUnique();
                e.HasOne(o => o.Tenant)
                 .WithMany(t => t.OutboundOrders)
                 .HasForeignKey(o => o.TenantID)
                 .OnDelete(DeleteBehavior.Restrict);
            });

            mb.Entity<OutboundOrderLine>(e => {
                e.HasOne(l => l.PickLocation)
                 .WithMany()
                 .HasForeignKey(l => l.PickLocationID)
                 .OnDelete(DeleteBehavior.SetNull);
            });

            // ── VASOrder ─────────────────────────────────────────
            mb.Entity<VASOrder>(e => {
                e.Ignore(v => v.TotalCharge); // computed in memory
                e.HasOne(v => v.Tenant)
                 .WithMany()
                 .HasForeignKey(v => v.TenantID)
                 .OnDelete(DeleteBehavior.Restrict);
            });

            // ── Billing ─────────────────────────────────────────
            mb.Entity<Billing>(e => {
                e.Ignore(b => b.GrandTotal);
                e.HasOne(b => b.Tenant)
                 .WithMany(t => t.Billings)
                 .HasForeignKey(b => b.TenantID)
                 .OnDelete(DeleteBehavior.Restrict);
            });

            // ── User ────────────────────────────────────────────
            mb.Entity<User>(e => {
                e.HasIndex(u => u.Username).IsUnique();
                e.HasOne(u => u.Tenant)
                 .WithMany(t => t.Users)
                 .HasForeignKey(u => u.TenantID)
                 .OnDelete(DeleteBehavior.SetNull);
            });

            // ── DailyOccupancySnapshot index ────────────────────
            mb.Entity<DailyOccupancySnapshot>(e => {
                e.HasIndex(s => new { s.SnapshotDate, s.TenantID, s.LocationID }).IsUnique();
                e.HasOne(s => s.Tenant)
                 .WithMany()
                 .HasForeignKey(s => s.TenantID)
                 .OnDelete(DeleteBehavior.Restrict);
                e.HasOne(s => s.Location)
                 .WithMany()
                 .HasForeignKey(s => s.LocationID)
                 .OnDelete(DeleteBehavior.Restrict);
            });

            // ── Seed Data ────────────────────────────────────────
            mb.Entity<Zone>().HasData(
                new Zone { ZoneID = 1, ZoneName = "Zone-A (Fast Moving)", ZoneCode = "ZA", TotalSqFt = 3000 },
                new Zone { ZoneID = 2, ZoneName = "Zone-B (Heavy Items)", ZoneCode = "ZB", TotalSqFt = 4000 },
                new Zone { ZoneID = 3, ZoneName = "Zone-C (Cold Storage)", ZoneCode = "ZC", TotalSqFt = 1500 },
                new Zone { ZoneID = 4, ZoneName = "Zone-D (Bulk/Open)", ZoneCode = "ZD", TotalSqFt = 3500 }
            );

            mb.Entity<LocationType>().HasData(
                new LocationType { TypeID = 1, TypeName = "Rack", BillingUnit = "per_unit" },
                new LocationType { TypeID = 2, TypeName = "Tak/Shelf", BillingUnit = "per_unit" },
                new LocationType { TypeID = 3, TypeName = "Pallet Position", BillingUnit = "per_unit" },
                new LocationType { TypeID = 4, TypeName = "Open Space", BillingUnit = "per_sqft" },
                new LocationType { TypeID = 5, TypeName = "Cold Storage", BillingUnit = "per_sqft" }
            );

            mb.Entity<Category>().HasData(
                new Category { CategoryID = 1, CategoryName = "FMCG" },
                new Category { CategoryID = 2, CategoryName = "Electronics" },
                new Category { CategoryID = 3, CategoryName = "Pharmaceutical" },
                new Category { CategoryID = 4, CategoryName = "Garments" },
                new Category { CategoryID = 5, CategoryName = "Food & Beverage" },
                new Category { CategoryID = 6, CategoryName = "Raw Materials" },
                new Category { CategoryID = 7, CategoryName = "Finished Goods" }
            );
        }
    }
}