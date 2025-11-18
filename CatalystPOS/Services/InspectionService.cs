using CatalystPOS.Data;
using Microsoft.EntityFrameworkCore;

namespace CatalystPOS.Services;

public class InspectionService
{
    private readonly AppDbContext _db;

    public InspectionService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<List<Inspection>> GetInspectionsByRepairOrderIdAsync(long repairOrderId)
    {
        var inspections = await _db.Inspections
            .Include(i => i.Technician)
            .Include(i => i.Items)
                .ThenInclude(item => item.Images)
            .Where(i => i.RepairOrderId == repairOrderId)
            .AsSplitQuery()
            .ToListAsync();
        
        // Order in memory to avoid SQLite DateTimeOffset limitation
        return inspections.OrderBy(i => i.CreatedAt).ToList();
    }

    public async Task<Inspection?> GetByIdAsync(long id)
    {
        return await _db.Inspections
            .Include(i => i.Technician)
            .Include(i => i.Items)
                .ThenInclude(item => item.Images)
            .AsSplitQuery()
            .FirstOrDefaultAsync(i => i.Id == id);
    }

    public async Task<Inspection> CreateAsync(Inspection inspection)
    {
        inspection.CreatedAt = DateTimeOffset.UtcNow;
        _db.Inspections.Add(inspection);
        await _db.SaveChangesAsync();
        return inspection;
    }

    public async Task<Inspection> UpdateAsync(Inspection inspection)
    {
        inspection.UpdatedAt = DateTimeOffset.UtcNow;
        _db.Inspections.Update(inspection);
        await _db.SaveChangesAsync();
        return inspection;
    }

    public async Task DeleteAsync(long id)
    {
        var inspection = await _db.Inspections.FirstOrDefaultAsync(i => i.Id == id);
        
        if (inspection != null)
        {
            _db.Inspections.Remove(inspection);
            await _db.SaveChangesAsync();
        }
    }
}

