using CatalystPOS.Data;
using Microsoft.EntityFrameworkCore;

namespace CatalystPOS.Services;

public class VendorService
{
    private readonly AppDbContext _db;

    public VendorService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<List<Vendor>> GetVendorsAsync(bool? isActive = null)
    {
        var query = _db.Vendors.AsQueryable();

        if (isActive.HasValue)
        {
            query = query.Where(v => v.IsActive == isActive.Value);
        }

        var vendors = await query.OrderBy(v => v.Name).ToListAsync();
        return vendors;
    }

    public async Task<Vendor?> GetVendorByIdAsync(long id)
    {
        return await _db.Vendors.FindAsync(id);
    }

    public async Task<Vendor> CreateVendorAsync(Vendor vendor)
    {
        vendor.CreatedAt = DateTimeOffset.UtcNow;
        vendor.UpdatedAt = DateTimeOffset.UtcNow;
        _db.Vendors.Add(vendor);
        await _db.SaveChangesAsync();
        return vendor;
    }

    public async Task<Vendor> UpdateVendorAsync(Vendor vendor)
    {
        vendor.UpdatedAt = DateTimeOffset.UtcNow;
        _db.Vendors.Update(vendor);
        await _db.SaveChangesAsync();
        return vendor;
    }

    public async Task DeleteVendorAsync(long id)
    {
        var vendor = await _db.Vendors.FindAsync(id);
        if (vendor != null)
        {
            vendor.IsActive = false;
            vendor.UpdatedAt = DateTimeOffset.UtcNow;
            await _db.SaveChangesAsync();
        }
    }
}

