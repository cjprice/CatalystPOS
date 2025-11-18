using CatalystPOS.Data;
using Microsoft.EntityFrameworkCore;

namespace CatalystPOS.Services;

public class JobService
{
    private readonly AppDbContext _db;

    public JobService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<List<Job>> GetJobsByRepairOrderIdAsync(long repairOrderId)
    {
        var jobs = await _db.Jobs
            .Include(j => j.Items)
            .Where(j => j.RepairOrderId == repairOrderId)
            .ToListAsync();
        
        // Order in memory to avoid SQLite DateTimeOffset limitation
        return jobs.OrderBy(j => j.CreatedAt).ToList();
    }

    public async Task<Job?> GetByIdAsync(long id)
    {
        return await _db.Jobs
            .Include(j => j.Items)
            .FirstOrDefaultAsync(j => j.Id == id);
    }

    public async Task<Job> CreateAsync(Job job)
    {
        job.CreatedAt = DateTimeOffset.UtcNow;
        _db.Jobs.Add(job);
        await _db.SaveChangesAsync();
        return job;
    }

    public async Task<Job> UpdateAsync(Job job)
    {
        job.UpdatedAt = DateTimeOffset.UtcNow;
        
        // Get existing items from database
        var existingItems = await _db.RepairOrderItems
            .Where(i => i.JobId == job.Id)
            .ToListAsync();
        
        // Find items to delete (existing items not in the new list)
        var newItemIds = job.Items.Where(i => i.Id > 0).Select(i => i.Id).ToHashSet();
        var itemsToDelete = existingItems.Where(i => !newItemIds.Contains(i.Id)).ToList();
        
        // Delete removed items
        foreach (var item in itemsToDelete)
        {
            _db.RepairOrderItems.Remove(item);
        }
        
        // Update or add items
        foreach (var item in job.Items)
        {
            if (item.Id > 0)
            {
                // Update existing item
                _db.RepairOrderItems.Update(item);
            }
            else
            {
                // Add new item
                _db.RepairOrderItems.Add(item);
            }
        }
        
        _db.Jobs.Update(job);
        await _db.SaveChangesAsync();
        return job;
    }

    public async Task DeleteAsync(long id)
    {
        var job = await _db.Jobs
            .Include(j => j.Items)
            .FirstOrDefaultAsync(j => j.Id == id);
        
        if (job != null)
        {
            _db.Jobs.Remove(job);
            await _db.SaveChangesAsync();
        }
    }
}

