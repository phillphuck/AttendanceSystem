using AttendanceSystem.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AttendanceSystem.Infrastructure.Repository;

public class Repository<T> : IRepository<T> where T : class
{
    private readonly AttendanceDbContext _context;
    private readonly DbSet<T> _entities;

    public Repository(AttendanceDbContext context)
    {
        _context = context;
        _entities = context.Set<T>();
    }

    public async Task<List<T>> GetAllAsync()
    {
        return await _entities.AsNoTracking().ToListAsync();
    }

    public async Task<T?> GetByIdAsync(Guid id)
    {
        return await _entities.FindAsync(id);
    }

    public async Task<T> AddAsync(T entity)
    {
        await _entities.AddAsync(entity);
        await _context.SaveChangesAsync();

        return entity;
    }

    public async Task UpdateAsync(T entity)
    {
        _entities.Update(entity);
        await _context.SaveChangesAsync();
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        var entity = await _entities.FindAsync(id);

        if (entity == null)
            return false;

        _entities.Remove(entity);
        await _context.SaveChangesAsync();

        return true;
    }
}