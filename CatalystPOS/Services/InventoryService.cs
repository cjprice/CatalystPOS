using CatalystPOS.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace CatalystPOS.Services;

public class InventoryService
{
    private readonly AppDbContext _db;
    private readonly IMemoryCache _cache;

    public InventoryService(AppDbContext db, IMemoryCache cache)
    {
        _db = db;
        _cache = cache;
    }

    public async Task<List<Part>> GetPartsAsync(string? searchTerm = null, bool? isActive = null, bool? lowStockOnly = false)
    {
        var versionKey = "parts:version";
        var currentVersion = _cache.GetOrCreate(versionKey, _ => DateTimeOffset.UtcNow.Ticks);
        
        var cacheKey = $"parts:v{currentVersion}:search:{searchTerm ?? ""}:active:{isActive}:lowStock:{lowStockOnly}";
        if (_cache.TryGetValue(cacheKey, out List<Part>? cachedParts))
        {
            return cachedParts!;
        }

        var query = _db.Parts
            .Include(p => p.Applications)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var search = searchTerm.ToLower();
            query = query.Where(p => 
                p.PartNumber.ToLower().Contains(search) ||
                p.Brand.ToLower().Contains(search) ||
                p.Description.ToLower().Contains(search));
        }

        if (isActive.HasValue)
        {
            query = query.Where(p => p.IsActive == isActive.Value && !p.IsObsolete);
        }

        if (lowStockOnly == true)
        {
            query = query.Where(p => p.QuantityOnHand <= p.ReorderPoint);
        }

        var parts = await query.ToListAsync();
        var result = parts.OrderBy(p => p.PartNumber).ToList();
        
        _cache.Set(cacheKey, result, TimeSpan.FromMinutes(1));
        return result;
    }

    public async Task<Part?> GetPartByIdAsync(long id)
    {
        return await _db.Parts
            .Include(p => p.Applications)
            .Include(p => p.Transactions.OrderByDescending(t => t.Timestamp).Take(50))
            .AsSplitQuery()
            .FirstOrDefaultAsync(p => p.Id == id);
    }

    public async Task<List<Part>> GetPartsByVehicleAsync(int year, string make, string model, string? engine = null)
    {
        var query = _db.PartApplications
            .Where(a => a.Year == year && 
                       a.Make != null && a.Make.ToLower() == make.ToLower() &&
                       a.Model != null && a.Model.ToLower() == model.ToLower())
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(engine))
        {
            query = query.Where(a => a.Engine != null && a.Engine.ToLower() == engine.ToLower());
        }

        var applications = await query
            .Include(a => a.Part)
            .ToListAsync();

        return applications
            .Where(a => a.Part != null && a.Part.IsActive && !a.Part.IsObsolete)
            .Select(a => a.Part!)
            .Distinct()
            .OrderBy(p => p.PartNumber)
            .ToList();
    }

    public async Task<List<Part>> GetPartsByVehicleExcludingRoAsync(int year, string make, string model, string? engine, long repairOrderId)
    {
        // Get all parts for the vehicle
        var allParts = await GetPartsByVehicleAsync(year, make, model, engine);

        // Get part IDs already on this repair order
        var existingPartIds = await _db.RepairOrderItems
            .Where(i => i.RepairOrderId == repairOrderId && 
                       i.PartId.HasValue && 
                       i.Type == RepairOrderItemType.Part)
            .Select(i => i.PartId!.Value)
            .Distinct()
            .ToListAsync();

        // Filter out parts already on the RO
        return allParts
            .Where(p => !existingPartIds.Contains(p.Id))
            .ToList();
    }

    public async Task<Part> CreatePartAsync(Part part)
    {
        part.CreatedAt = DateTimeOffset.UtcNow;
        part.UpdatedAt = DateTimeOffset.UtcNow;
        _db.Parts.Add(part);
        await _db.SaveChangesAsync();
        
        InvalidatePartsCache();
        return part;
    }

    public async Task<Part> UpdatePartAsync(Part part)
    {
        part.UpdatedAt = DateTimeOffset.UtcNow;
        _db.Parts.Update(part);
        await _db.SaveChangesAsync();
        
        InvalidatePartsCache();
        return part;
    }

    public async Task DeletePartAsync(long id)
    {
        var part = await _db.Parts.FindAsync(id);
        if (part != null)
        {
            part.IsObsolete = true;
            part.IsActive = false;
            part.UpdatedAt = DateTimeOffset.UtcNow;
            await _db.SaveChangesAsync();
            
            InvalidatePartsCache();
        }
    }
    
    private void InvalidatePartsCache()
    {
        _cache.Set("parts:version", DateTimeOffset.UtcNow.Ticks);
    }

    public async Task<List<Part>> GetLowStockPartsAsync()
    {
        var parts = await _db.Parts
            .Where(p => p.IsActive && !p.IsObsolete && p.QuantityOnHand <= p.ReorderPoint)
            .OrderBy(p => p.QuantityOnHand)
            .ToListAsync();
        return parts;
    }

    public async Task AdjustInventoryAsync(long partId, decimal quantity, InventoryTransactionType transactionType, string? reason = null, string? referenceNumber = null, long? userId = null)
    {
        var part = await _db.Parts.FindAsync(partId);
        if (part == null) throw new ArgumentException("Part not found", nameof(partId));

        var transaction = new InventoryTransaction
        {
            PartId = partId,
            TransactionType = transactionType,
            Quantity = quantity,
            Cost = part.Cost,
            ReferenceNumber = referenceNumber,
            UserId = userId,
            Notes = reason,
            Timestamp = DateTimeOffset.UtcNow
        };

        switch (transactionType)
        {
            case InventoryTransactionType.Receive:
            case InventoryTransactionType.Return:
                part.QuantityOnHand += quantity;
                break;
            case InventoryTransactionType.Issue:
                part.QuantityOnHand -= quantity;
                if (part.QuantityOnHand < 0) part.QuantityOnHand = 0;
                break;
            case InventoryTransactionType.Adjust:
                part.QuantityOnHand = quantity;
                break;
        }

        part.UpdatedAt = DateTimeOffset.UtcNow;
        _db.InventoryTransactions.Add(transaction);
        await _db.SaveChangesAsync();
        
        InvalidatePartsCache();
    }

    public async Task<List<InventoryTransaction>> GetPartTransactionsAsync(long partId, int limit = 100)
    {
        return await _db.InventoryTransactions
            .Where(t => t.PartId == partId)
            .OrderByDescending(t => t.Timestamp)
            .Take(limit)
            .ToListAsync();
    }
}

