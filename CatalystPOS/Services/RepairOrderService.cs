using CatalystPOS.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace CatalystPOS.Services;

public class RepairOrderService
{
    private readonly AppDbContext _db;
    private readonly SettingsService _settingsService;
    private readonly InventoryService _inventoryService;
    private readonly PurchaseOrderService _purchaseOrderService;
    private readonly IMemoryCache _cache;

    public RepairOrderService(AppDbContext db, SettingsService settingsService, InventoryService inventoryService, PurchaseOrderService purchaseOrderService, IMemoryCache cache)
    {
        _db = db;
        _settingsService = settingsService;
        _inventoryService = inventoryService;
        _purchaseOrderService = purchaseOrderService;
        _cache = cache;
    }

    public async Task<List<RepairOrder>> GetRepairOrdersAsync(RepairOrderStatus? status = null)
    {
        var versionKey = "repairorders:version";
        var currentVersion = _cache.GetOrCreate(versionKey, _ => DateTimeOffset.UtcNow.Ticks);
        
        var cacheKey = $"repairorders:v{currentVersion}:status:{status?.ToString() ?? "all"}";
        if (_cache.TryGetValue(cacheKey, out List<RepairOrder>? cachedRos))
        {
            return cachedRos!;
        }

        var query = _db.RepairOrders
            .Include(r => r.Customer)
            .Include(r => r.Vehicle)
                .ThenInclude(v => v!.VinData)
            .AsQueryable();

        if (status.HasValue)
        {
            query = query.Where(r => r.Status == status.Value);
        }

        var results = await query.ToListAsync();
        var ordered = results.OrderByDescending(r => r.OpenedAt).ToList();
        
        _cache.Set(cacheKey, ordered, TimeSpan.FromSeconds(30));
        return ordered;
    }

    public async Task<RepairOrder?> GetByNumberAsync(string number)
    {
        return await _db.RepairOrders
            .Include(r => r.Customer)
            .Include(r => r.Vehicle)
                .ThenInclude(v => v!.VinData)
            .Include(r => r.Items)
            .Include(r => r.Estimates)
            .Include(r => r.Jobs)
                .ThenInclude(j => j.Items)
            .AsSplitQuery()
            .FirstOrDefaultAsync(r => r.Number == number);
    }

    public async Task<RepairOrder> CreateAsync(RepairOrder ro)
    {
        if (string.IsNullOrWhiteSpace(ro.Number))
        {
            ro.Number = await GenerateRoNumberAsync();
        }
        
        ro.OpenedAt = DateTimeOffset.UtcNow;
        ro.Status = RepairOrderStatus.New;
        
        // Set MileageIn from vehicle if not already set
        if (!ro.MileageIn.HasValue && ro.VehicleId > 0)
        {
            var vehicle = await _db.Vehicles.FindAsync(ro.VehicleId);
            if (vehicle?.Mileage.HasValue == true)
            {
                ro.MileageIn = vehicle.Mileage.Value;
            }
        }
        
        _db.RepairOrders.Add(ro);
        await _db.SaveChangesAsync();
        
        InvalidateRepairOrderCache();
        return ro;
    }

    private async Task<string> GenerateRoNumberAsync()
    {
        // Get RO starting number from settings (default: 1)
        var startingNumber = await _settingsService.GetIntValueAsync("RoStartingNumber", 1);
        
        using var transaction = await _db.Database.BeginTransactionAsync();
        try
        {
            var sequence = await _db.Sequences
                .FirstOrDefaultAsync(s => s.Name == "RO-Sequence");
            
            if (sequence == null)
            {
                // Initialize with starting number - 1, so first RO will be the starting number
                sequence = new Sequence { Name = "RO-Sequence", Value = startingNumber - 1 };
                _db.Sequences.Add(sequence);
                await _db.SaveChangesAsync();
            }
            
            sequence.Value++;
            await _db.SaveChangesAsync();
            await transaction.CommitAsync();
            
            // Format as 5-digit number: RO-#####
            return $"RO-{sequence.Value:D5}";
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<List<RepairOrder>> GetByCustomerIdAsync(long customerId)
    {
        var repairOrders = await _db.RepairOrders
            .Include(r => r.Customer)
            .Include(r => r.Vehicle)
                .ThenInclude(v => v!.VinData)
            .Include(r => r.Items)
            .Where(r => r.CustomerId == customerId)
            .ToListAsync();
        
        return repairOrders.OrderByDescending(r => r.OpenedAt).ToList();
    }

    public async Task UpdateAsync(RepairOrder ro)
    {
        _db.RepairOrders.Update(ro);
        await _db.SaveChangesAsync();
        
        InvalidateRepairOrderCache();
    }
    
    private void InvalidateRepairOrderCache()
    {
        _cache.Set("repairorders:version", DateTimeOffset.UtcNow.Ticks);
        // Also invalidate dashboard cache
        _cache.Set("dashboard:ro:version", DateTimeOffset.UtcNow.Ticks);
    }

    public async Task TakePartFromInventoryAsync(long itemId)
    {
        var item = await _db.RepairOrderItems
            .Include(i => i.Part)
            .FirstOrDefaultAsync(i => i.Id == itemId);

        if (item == null) throw new ArgumentException("Repair order item not found", nameof(itemId));
        if (item.PartId == null) throw new InvalidOperationException("Item does not have a part linked");
        if (item.Part == null) throw new InvalidOperationException("Part not found");

        var part = await _inventoryService.GetPartByIdAsync(item.PartId.Value);
        if (part == null) throw new InvalidOperationException("Part not found in inventory");

        if (part.QuantityOnHand < item.Qty)
        {
            throw new InvalidOperationException($"Insufficient inventory. Available: {part.QuantityOnHand}, Needed: {item.Qty}");
        }

        await _inventoryService.AdjustInventoryAsync(
            item.PartId.Value,
            item.Qty,
            InventoryTransactionType.Issue,
            $"Issued for RO item {itemId}",
            item.RepairOrder?.Number,
            null
        );

        item.Status = RepairOrderItemStatus.Staged;
        await _db.SaveChangesAsync();
    }

    public async Task<PurchaseOrder> OrderPartFromVendorAsync(long itemId, long vendorId, string? poReference = null, decimal? shipping = null, decimal? tax = null)
    {
        var item = await _db.RepairOrderItems
            .Include(i => i.Part)
            .Include(i => i.RepairOrder)
            .FirstOrDefaultAsync(i => i.Id == itemId);

        if (item == null) throw new ArgumentException("Repair order item not found", nameof(itemId));
        if (item.PartId == null) throw new InvalidOperationException("Item does not have a part linked");
        if (item.RepairOrderId == 0) throw new InvalidOperationException("Item does not have a repair order linked");

        var vendor = await _db.Vendors.FindAsync(vendorId);
        if (vendor == null) throw new ArgumentException("Vendor not found", nameof(vendorId));

        var po = new PurchaseOrder
        {
            RepairOrderId = item.RepairOrderId,
            VendorId = vendorId,
            SupplierName = vendor.Name,
            Reference = poReference,
            Shipping = shipping ?? 0,
            Tax = tax ?? 0,
            Items = new List<PurchaseOrderItem>
            {
                new PurchaseOrderItem
                {
                    PartId = item.PartId.Value,
                    RepairOrderItemId = itemId,
                    QuantityOrdered = item.Qty,
                    UnitCost = item.Cost ?? 0,
                    Core = item.Core
                }
            }
        };

        var createdPo = await _purchaseOrderService.CreatePurchaseOrderAsync(po);

        item.PurchaseOrderId = createdPo.Id;
        item.Status = RepairOrderItemStatus.Ordered;
        await _db.SaveChangesAsync();

        return createdPo;
    }
}

