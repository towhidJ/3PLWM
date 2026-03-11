using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;
using Warehouse.Application.Interface;
using Warehouse.Infrastructure.Data;

namespace Warehouse.Infrastructure.Repository
{
    public class Repository<T> : IRepository<T> where T : class
    {
        protected readonly WmsDbContext _db;
        protected readonly DbSet<T> _set;

        public Repository(WmsDbContext db)
        {
            _db = db;
            _set = db.Set<T>();
        }

        public async Task<T?> GetByIdAsync(int id) => await _set.FindAsync(id);
        public async Task<List<T>> GetAllAsync() => await _set.ToListAsync();
        public async Task<T> AddAsync(T entity) { await _set.AddAsync(entity); return entity; }
        public Task UpdateAsync(T entity) { _set.Update(entity); return Task.CompletedTask; }
        public Task DeleteAsync(T entity) { _set.Remove(entity); return Task.CompletedTask; }
        public async Task<int> SaveChangesAsync() => await _db.SaveChangesAsync();
    }
}
