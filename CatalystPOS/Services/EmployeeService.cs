using CatalystPOS.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace CatalystPOS.Services;

public class EmployeeService
{
    private readonly AppDbContext _db;
    private readonly IMemoryCache _cache;

    public EmployeeService(AppDbContext db, IMemoryCache cache)
    {
        _db = db;
        _cache = cache;
    }

    public async Task<List<Employee>> GetAllAsync(bool includeInactive = false)
    {
        var cacheKey = $"employees:all:{includeInactive}";
        if (_cache.TryGetValue(cacheKey, out List<Employee>? cachedEmployees))
        {
            return cachedEmployees!;
        }

        var query = _db.Employees.AsQueryable();
        
        if (!includeInactive)
        {
            query = query.Where(e => e.IsActive);
        }
        
        var employees = await query.OrderBy(e => e.LastName).ThenBy(e => e.FirstName).ToListAsync();
        
        _cache.Set(cacheKey, employees, TimeSpan.FromMinutes(2));
        return employees;
    }

    public async Task<Employee?> GetByIdAsync(long id)
    {
        var cacheKey = $"employee:{id}";
        if (_cache.TryGetValue(cacheKey, out Employee? cachedEmployee))
        {
            return cachedEmployee;
        }

        var employee = await _db.Employees.FindAsync(id);
        if (employee != null)
        {
            _cache.Set(cacheKey, employee, TimeSpan.FromMinutes(5));
        }
        
        return employee;
    }

    public async Task<Employee> CreateAsync(Employee employee)
    {
        employee.CreatedAt = DateTimeOffset.UtcNow;
        employee.UpdatedAt = DateTimeOffset.UtcNow;
        _db.Employees.Add(employee);
        await _db.SaveChangesAsync();
        
        _cache.Remove("employees:all:false");
        _cache.Remove("employees:all:true");
        return employee;
    }

    public async Task UpdateAsync(Employee employee)
    {
        employee.UpdatedAt = DateTimeOffset.UtcNow;
        _db.Employees.Update(employee);
        await _db.SaveChangesAsync();
        
        _cache.Remove("employees:all:false");
        _cache.Remove("employees:all:true");
        _cache.Remove($"employee:{employee.Id}");
    }

    public async Task DeleteAsync(long id)
    {
        var employee = await _db.Employees.FindAsync(id);
        if (employee != null)
        {
            _db.Employees.Remove(employee);
            await _db.SaveChangesAsync();
            
            _cache.Remove("employees:all:false");
            _cache.Remove("employees:all:true");
        }
    }

    public async Task<bool> EmailExistsAsync(string email, long? excludeId = null)
    {
        var query = _db.Employees.Where(e => e.Email == email);
        if (excludeId.HasValue)
        {
            query = query.Where(e => e.Id != excludeId.Value);
        }
        return await query.AnyAsync();
    }
}

