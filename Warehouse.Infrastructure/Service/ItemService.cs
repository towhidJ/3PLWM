using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Warehouse.Application.DTOs;
using Warehouse.Application.Interface;
using Warehouse.Application.IService;
using Warehouse.Domain.Entities;
using Warehouse.Infrastructure.Data;

namespace Warehouse.Infrastructure.Service
{
    public class ItemService : IItemService
    {
        private readonly WmsDbContext _db;
        private readonly IInventoryRepository _invRepo;

        public ItemService(WmsDbContext db, IInventoryRepository invRepo)
        { _db = db; _invRepo = invRepo; }

        public async Task<PagedResult<ItemResponseDto>> GetByTenantAsync(int tenantID, QueryParams q)
        {
            var query = _db.Items
                .Include(i => i.Category)
                .Where(i => i.IsActive);

            if (!string.IsNullOrEmpty(q.Search))
                query = query.Where(i =>
                    i.ItemName.Contains(q.Search) ||
                    (i.SKU != null && i.SKU.Contains(q.Search)) ||
                    (i.Barcode != null && i.Barcode.Contains(q.Search)));

            var total = await query.CountAsync();
            var items = await query
                .OrderBy(i => i.ItemName)
                .Skip((q.Page - 1) * q.PageSize)
                .Take(q.PageSize)
                .ToListAsync();

            var dtos = new List<ItemResponseDto>();
            foreach (var item in items)
            {
                var stock = await _invRepo.GetTotalStockAsync(item.ItemID, tenantID);
                dtos.Add(MapDto(item, stock));
            }

            return new PagedResult<ItemResponseDto>(dtos, total, q.Page, q.PageSize,
                (int)Math.Ceiling(total / (double)q.PageSize));
        }

        public async Task<ItemResponseDto?> GetByIdAsync(int id)
        {
            var item = await _db.Items.Include(i => i.Category)
                .FirstOrDefaultAsync(i => i.ItemID == id);
            if (item == null) return null;

            var stock = await _db.Inventories
                .Where(i => i.ItemID == item.ItemID)
                .SumAsync(i => (int?)i.Quantity) ?? 0;

            return MapDto(item, stock);
        }

        public async Task<ItemResponseDto> CreateAsync(ItemCreateDto dto)
        {
            if (!string.IsNullOrWhiteSpace(dto.SKU) && await _db.Items.AnyAsync(i => i.SKU == dto.SKU))
                throw new InvalidOperationException("SKU already exists");

            if (!string.IsNullOrWhiteSpace(dto.Barcode) && await _db.Items.AnyAsync(i => i.Barcode == dto.Barcode))
                throw new InvalidOperationException("Barcode already exists");

            var item = new ItemMaster
            {
                CategoryID = dto.CategoryID,
                ItemName = dto.ItemName,
                SKU = dto.SKU,
                Barcode = dto.Barcode,
                Description = dto.Description,
                Weight_KG = dto.Weight_KG,
                UOM = dto.UOM,
                ReorderLevel = dto.ReorderLevel,
                ExpiryTracking = dto.ExpiryTracking,
                BatchTracking = dto.BatchTracking
            };
            _db.Items.Add(item);
            await _db.SaveChangesAsync();
            return MapDto(item, 0);
        }

        public async Task<ItemResponseDto?> GetByBarcodeAsync(string barcode)
        {
            var item = await _db.Items.Include(i => i.Category)
                .FirstOrDefaultAsync(i => i.Barcode == barcode || i.SKU == barcode);
            if (item == null) return null;

            var stock = await _db.Inventories
                .Where(i => i.ItemID == item.ItemID)
                .SumAsync(i => (int?)i.Quantity) ?? 0;

            return MapDto(item, stock);
        }

        private static ItemResponseDto MapDto(ItemMaster i, int stock) => new(
            i.ItemID, i.ItemName, i.SKU, i.Barcode,
            i.Category?.CategoryName ?? "", i.UOM,
            i.ReorderLevel, i.ExpiryTracking, stock, i.CreatedAt);
    }
}
