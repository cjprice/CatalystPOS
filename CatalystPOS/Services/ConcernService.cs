using CatalystPOS.Data;
using Microsoft.EntityFrameworkCore;

namespace CatalystPOS.Services;

public class ConcernService
{
    private readonly AppDbContext _db;

    public ConcernService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<List<Concern>> GetConcernsByRepairOrderIdAsync(long repairOrderId)
    {
        var concerns = await _db.Concerns
            .Where(c => c.RepairOrderId == repairOrderId)
            .ToListAsync();
        
        // Order in memory to avoid SQLite DateTimeOffset limitation
        return concerns.OrderBy(c => c.CreatedAt).ToList();
    }

    public async Task<Concern?> GetByIdAsync(long id)
    {
        return await _db.Concerns.FirstOrDefaultAsync(c => c.Id == id);
    }

    public async Task<Concern> CreateAsync(Concern concern)
    {
        concern.CreatedAt = DateTimeOffset.UtcNow;
        _db.Concerns.Add(concern);
        await _db.SaveChangesAsync();
        return concern;
    }

    public async Task<Concern> UpdateAsync(Concern concern)
    {
        concern.UpdatedAt = DateTimeOffset.UtcNow;
        _db.Concerns.Update(concern);
        await _db.SaveChangesAsync();
        return concern;
    }

    public async Task DeleteAsync(long id)
    {
        var concern = await _db.Concerns.FirstOrDefaultAsync(c => c.Id == id);
        
        if (concern != null)
        {
            _db.Concerns.Remove(concern);
            await _db.SaveChangesAsync();
        }
    }
}

