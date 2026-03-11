using System;
using System.Collections.Generic;
using System.Text;
using Warehouse.Application.DTOs;
using Warehouse.Application.Interface;
using Warehouse.Application.IService;
using Warehouse.Domain.Entities;

namespace Warehouse.Infrastructure.Service
{
    public class TenantService : ITenantService
    {
        private readonly ITenantRepository _repo;
        private readonly IBillingRepository _billRepo;
        private readonly ILocationRepository _locRepo;

        public TenantService(ITenantRepository repo, IBillingRepository billRepo,
            ILocationRepository locRepo)
        { _repo = repo; _billRepo = billRepo; _locRepo = locRepo; }

        public async Task<PagedResult<TenantResponseDto>> GetAllAsync(QueryParams q)
        {
            var tenants = await _repo.GetActiveTenantsAsync();
            if (!string.IsNullOrEmpty(q.Search))
                tenants = tenants.Where(t =>
                    t.TenantName.Contains(q.Search, StringComparison.OrdinalIgnoreCase) ||
                    (t.ContactEmail ?? "").Contains(q.Search, StringComparison.OrdinalIgnoreCase))
                    .ToList();

            var total = tenants.Count;
            var items = tenants.Skip((q.Page - 1) * q.PageSize).Take(q.PageSize).ToList();

            var dtos = new List<TenantResponseDto>();
            foreach (var t in items)
            {
                var locs = await _locRepo.GetByTenantAsync(t.TenantID);
                var balance = await _billRepo.GetOutstandingBalanceAsync(t.TenantID);
                dtos.Add(MapToDto(t, locs.Count, balance));
            }

            return new PagedResult<TenantResponseDto>(dtos, total, q.Page, q.PageSize,
                (int)Math.Ceiling(total / (double)q.PageSize));
        }

        public async Task<TenantResponseDto?> GetByIdAsync(int id)
        {
            var t = await _repo.GetByIdAsync(id);
            if (t == null) return null;
            var locs = await _locRepo.GetByTenantAsync(id);
            var balance = await _billRepo.GetOutstandingBalanceAsync(id);
            return MapToDto(t, locs.Count, balance);
        }

        public async Task<TenantResponseDto> CreateAsync(TenantCreateDto dto)
        {
            if (await _repo.EmailExistsAsync(dto.ContactEmail ?? ""))
                throw new InvalidOperationException("Email already registered");

            var t = new Tenant
            {
                TenantName = dto.TenantName,
                ContactPerson = dto.ContactPerson,
                ContactEmail = dto.ContactEmail,
                ContactPhone = dto.ContactPhone,
                Address = dto.Address,
                BillingCycle = dto.BillingCycle,
                FixedTakRate = dto.FixedTakRate,
                DailyTakRate = dto.DailyTakRate,
                SqFtRate = dto.SqFtRate,
                InboundRate = dto.InboundRate,
                OutboundRate = dto.OutboundRate,
                CreditLimit = dto.CreditLimit
            };
            await _repo.AddAsync(t);
            await _repo.SaveChangesAsync();
            return MapToDto(t, 0, 0);
        }

        public async Task<TenantResponseDto?> UpdateAsync(int id, TenantUpdateDto dto)
        {
            var t = await _repo.GetByIdAsync(id);
            if (t == null) return null;
            if (dto.TenantName != null) t.TenantName = dto.TenantName;
            if (dto.ContactEmail != null) t.ContactEmail = dto.ContactEmail;
            if (dto.FixedTakRate != null) t.FixedTakRate = dto.FixedTakRate.Value;
            if (dto.DailyTakRate != null) t.DailyTakRate = dto.DailyTakRate.Value;
            if (dto.SqFtRate != null) t.SqFtRate = dto.SqFtRate.Value;
            if (dto.InboundRate != null) t.InboundRate = dto.InboundRate.Value;
            if (dto.OutboundRate != null) t.OutboundRate = dto.OutboundRate.Value;
            if (dto.CreditLimit != null) t.CreditLimit = dto.CreditLimit.Value;
            if (dto.IsActive != null) t.IsActive = dto.IsActive.Value;
            t.UpdatedAt = DateTime.UtcNow;
            await _repo.UpdateAsync(t);
            await _repo.SaveChangesAsync();
            var locs = await _locRepo.GetByTenantAsync(id);
            var balance = await _billRepo.GetOutstandingBalanceAsync(id);
            return MapToDto(t, locs.Count, balance);
        }

        public async Task<bool> DeactivateAsync(int id)
        {
            var t = await _repo.GetByIdAsync(id);
            if (t == null) return false;
            t.IsActive = false; t.UpdatedAt = DateTime.UtcNow;
            await _repo.UpdateAsync(t);
            await _repo.SaveChangesAsync();
            return true;
        }

        private static TenantResponseDto MapToDto(Tenant t, int locCount, decimal balance)
            => new(t.TenantID, t.TenantName, t.ContactEmail, t.ContactPhone,
                   t.BillingCycle, t.FixedTakRate, t.DailyTakRate, t.SqFtRate,
                   t.InboundRate, t.OutboundRate, t.CreditLimit,
                   t.IsActive, t.CreatedAt, locCount, balance);
    }

}
