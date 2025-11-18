using CatalystPOS.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace CatalystPOS.Services;

public class CustomerService
{
    private readonly AppDbContext _db;
    private readonly IMemoryCache _cache;

    public CustomerService(AppDbContext db, IMemoryCache cache)
    {
        _db = db;
        _cache = cache;
    }

    public async Task<List<Customer>> GetAllAsync()
    {
        const string cacheKey = "customers:all";
        if (_cache.TryGetValue(cacheKey, out List<Customer>? cachedCustomers))
        {
            return cachedCustomers!;
        }

        var customers = await _db.Customers
            .OrderBy(c => c.LastName)
            .ThenBy(c => c.FirstName)
            .ToListAsync();
        
        _cache.Set(cacheKey, customers, TimeSpan.FromMinutes(2));
        return customers;
    }

    public async Task<Customer?> GetByIdAsync(long id)
    {
        return await _db.Customers
            .Include(c => c.Vehicles)
            .FirstOrDefaultAsync(c => c.Id == id);
    }

    public async Task<Customer> CreateAsync(Customer customer)
    {
        _db.Customers.Add(customer);
        await _db.SaveChangesAsync();
        
        _cache.Remove("customers:all");
        // Also invalidate dashboard cache
        _cache.Set("dashboard:customers:version", DateTimeOffset.UtcNow.Ticks);
        return customer;
    }

    public async Task UpdateAsync(Customer customer)
    {
        _db.Customers.Update(customer);
        await _db.SaveChangesAsync();
        
        _cache.Remove("customers:all");
        // Also invalidate dashboard cache
        _cache.Set("dashboard:customers:version", DateTimeOffset.UtcNow.Ticks);
    }
}

