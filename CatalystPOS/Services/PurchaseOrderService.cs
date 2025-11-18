using CatalystPOS.Data;
using Microsoft.EntityFrameworkCore;

namespace CatalystPOS.Services;

public class PurchaseOrderService
{
    private readonly AppDbContext _db;
    private readonly InventoryService _inventoryService;

    public PurchaseOrderService(AppDbContext db, InventoryService inventoryService)
    {
        _db = db;
        _inventoryService = inventoryService;
    }

    public async Task<List<PurchaseOrder>> GetPurchaseOrdersAsync(PurchaseOrderStatus? status = null)
    {
        var query = _db.PurchaseOrders
            .Include(po => po.Items)
                .ThenInclude(item => item.Part)
            .AsQueryable();

        if (status.HasValue)
        {
            query = query.Where(po => po.Status == status.Value);
        }

        var orders = await query.ToListAsync();
        return orders.OrderByDescending(po => po.OrderDate).ToList();
    }

    public async Task<PurchaseOrder?> GetPurchaseOrderByIdAsync(long id)
    {
        return await _db.PurchaseOrders
            .Include(po => po.Items)
                .ThenInclude(item => item.Part)
            .Include(po => po.TrackingNumbers)
            .Include(po => po.RepairOrder)
            .Include(po => po.Vendor)
            .AsSplitQuery()
            .FirstOrDefaultAsync(po => po.Id == id);
    }

    public async Task<List<PurchaseOrder>> GetPurchaseOrdersByRepairOrderIdAsync(long roId)
    {
        return await _db.PurchaseOrders
            .Include(po => po.Items)
                .ThenInclude(item => item.Part)
            .Include(po => po.TrackingNumbers)
            .Include(po => po.Vendor)
            .AsSplitQuery()
            .Where(po => po.RepairOrderId == roId)
            .OrderByDescending(po => po.OrderDate)
            .ToListAsync();
    }

    public async Task<PurchaseOrder> CreatePurchaseOrderAsync(PurchaseOrder po)
    {
        if (string.IsNullOrWhiteSpace(po.Number))
        {
            if (po.RepairOrderId.HasValue)
            {
                var ro = await _db.RepairOrders.FindAsync(po.RepairOrderId.Value);
                if (ro != null)
                {
                    var reference = string.IsNullOrWhiteSpace(po.Reference) ? "" : $"-{po.Reference}";
                    // Strip "RO-" prefix if it exists to avoid "RO-RO-00001"
                    var roNumber = ro.Number.StartsWith("RO-", StringComparison.OrdinalIgnoreCase) 
                        ? ro.Number.Substring(3) 
                        : ro.Number;
                    po.Number = $"RO-{roNumber}{reference}";
                }
                else
                {
                    po.Number = await GeneratePONumberAsync();
                }
            }
            else
            {
                po.Number = await GeneratePONumberAsync();
            }
        }

        po.OrderDate = DateTimeOffset.UtcNow;
        po.Status = PurchaseOrderStatus.Pending;
        po.CreatedAt = DateTimeOffset.UtcNow;
        po.UpdatedAt = DateTimeOffset.UtcNow;

        foreach (var item in po.Items)
        {
            item.TotalCost = (item.QuantityOrdered * item.UnitCost) + item.Core;
            item.CreatedAt = DateTimeOffset.UtcNow;
            item.UpdatedAt = DateTimeOffset.UtcNow;
        }

        var itemsSubtotal = po.Items.Sum(i => i.TotalCost);
        po.TotalAmount = itemsSubtotal + po.Shipping + po.Tax;

        _db.PurchaseOrders.Add(po);
        await _db.SaveChangesAsync();
        return po;
    }

    public async Task<PurchaseOrder> UpdatePurchaseOrderAsync(PurchaseOrder po)
    {
        po.UpdatedAt = DateTimeOffset.UtcNow;

        foreach (var item in po.Items)
        {
            item.TotalCost = (item.QuantityOrdered * item.UnitCost) + item.Core;
            item.UpdatedAt = DateTimeOffset.UtcNow;
        }

        var itemsSubtotal = po.Items.Sum(i => i.TotalCost);
        po.TotalAmount = itemsSubtotal + po.Shipping + po.Tax;

        _db.PurchaseOrders.Update(po);
        await _db.SaveChangesAsync();
        return po;
    }

    public async Task ReceivePurchaseOrderAsync(long poId, Dictionary<long, decimal> receivedQuantities, long? userId = null)
    {
        var po = await _db.PurchaseOrders
            .Include(po => po.Items)
                .ThenInclude(item => item.Part)
            .FirstOrDefaultAsync(po => po.Id == poId);

        if (po == null) throw new ArgumentException("Purchase order not found", nameof(poId));

        foreach (var item in po.Items)
        {
            if (receivedQuantities.TryGetValue(item.Id, out var receivedQty) && receivedQty > 0)
            {
                var qtyToReceive = Math.Min(receivedQty, item.QuantityOrdered - item.QuantityReceived);
                if (qtyToReceive > 0)
                {
                    item.QuantityReceived += qtyToReceive;
                    item.UpdatedAt = DateTimeOffset.UtcNow;

                    await _inventoryService.AdjustInventoryAsync(
                        item.PartId,
                        qtyToReceive,
                        InventoryTransactionType.Receive,
                        $"Received from PO {po.Number}",
                        po.Number,
                        userId
                    );

                    // Update RepairOrderItem status to Received if fully received
                    if (item.RepairOrderItemId.HasValue)
                    {
                        var roItem = await _db.RepairOrderItems.FindAsync(item.RepairOrderItemId.Value);
                        if (roItem != null && item.QuantityReceived >= item.QuantityOrdered)
                        {
                            roItem.Status = RepairOrderItemStatus.Received;
                        }
                    }
                }
            }
        }

        po.UpdatedAt = DateTimeOffset.UtcNow;

        if (po.Items.All(i => i.QuantityReceived >= i.QuantityOrdered))
        {
            po.Status = PurchaseOrderStatus.Received;
        }
        else if (po.Items.Any(i => i.QuantityReceived > 0))
        {
            po.Status = PurchaseOrderStatus.PartiallyReceived;
        }

        await _db.SaveChangesAsync();
    }

    public async Task<List<PurchaseOrder>> GetPendingPurchaseOrdersAsync()
    {
        return await _db.PurchaseOrders
            .Include(po => po.Items)
            .Where(po => po.Status == PurchaseOrderStatus.Pending || po.Status == PurchaseOrderStatus.PartiallyReceived)
            .OrderBy(po => po.ExpectedDate ?? po.OrderDate)
            .ToListAsync();
    }

    public async Task CancelPurchaseOrderAsync(long poId)
    {
        var po = await _db.PurchaseOrders.FindAsync(poId);
        if (po != null)
        {
            po.Status = PurchaseOrderStatus.Cancelled;
            po.UpdatedAt = DateTimeOffset.UtcNow;
            await _db.SaveChangesAsync();
        }
    }

    public async Task<PurchaseOrderTracking> AddTrackingNumberAsync(long poId, string trackingNumber, string? carrier = null)
    {
        var tracking = new PurchaseOrderTracking
        {
            PurchaseOrderId = poId,
            TrackingNumber = trackingNumber,
            Carrier = carrier,
            CreatedAt = DateTimeOffset.UtcNow
        };

        _db.PurchaseOrderTrackings.Add(tracking);
        await _db.SaveChangesAsync();
        return tracking;
    }

    public async Task RemoveTrackingNumberAsync(long trackingId)
    {
        var tracking = await _db.PurchaseOrderTrackings.FindAsync(trackingId);
        if (tracking != null)
        {
            _db.PurchaseOrderTrackings.Remove(tracking);
            await _db.SaveChangesAsync();
        }
    }

    private async Task<string> GeneratePONumberAsync()
    {
        using var transaction = await _db.Database.BeginTransactionAsync();
        try
        {
            var sequence = await _db.Sequences
                .FirstOrDefaultAsync(s => s.Name == "PO-Sequence");

            if (sequence == null)
            {
                sequence = new Sequence { Name = "PO-Sequence", Value = 0 };
                _db.Sequences.Add(sequence);
                await _db.SaveChangesAsync();
            }

            sequence.Value++;
            await _db.SaveChangesAsync();
            await transaction.CommitAsync();

            return $"PO-{sequence.Value:D6}";
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }
}

