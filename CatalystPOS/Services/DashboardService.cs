using CatalystPOS.Data;
using CatalystPOS.Utilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace CatalystPOS.Services;

public class DashboardService
{
    private readonly AppDbContext _db;
    private readonly IMemoryCache _cache;

    public DashboardService(AppDbContext db, IMemoryCache cache)
    {
        _db = db;
        _cache = cache;
    }

    public async Task<DashboardMetrics> GetMetricsAsync(DateTimeOffset? startDate = null, DateTimeOffset? endDate = null)
    {
        var now = DateTimeOffset.UtcNow;
        var currentStart = startDate ?? now.AddDays(-30);
        var currentEnd = endDate ?? now;
        
        var periodDays = (currentEnd - currentStart).TotalDays;
        var previousStart = currentStart.AddDays(-periodDays);
        var previousEnd = currentStart;

        // Use version-based cache for repair orders
        var roVersionKey = "dashboard:ro:version";
        var roVersion = _cache.GetOrCreate(roVersionKey, _ => DateTimeOffset.UtcNow.Ticks);
        var roCacheKey = $"dashboard:ros:v{roVersion}";
        
        List<RepairOrder>? allRos;
        if (!_cache.TryGetValue(roCacheKey, out allRos) || allRos == null)
        {
            allRos = await _db.RepairOrders
                .Include(r => r.Jobs)
                    .ThenInclude(j => j.Items)
                .ToListAsync();
            _cache.Set(roCacheKey, allRos, TimeSpan.FromMinutes(2));
        }

        var currentRos = allRos
            .Where(r => r.OpenedAt >= currentStart && r.OpenedAt <= currentEnd)
            .ToList();

        var previousRos = allRos
            .Where(r => r.OpenedAt >= previousStart && r.OpenedAt < previousEnd)
            .ToList();

        // Use version-based cache for customers
        var customerVersionKey = "dashboard:customers:version";
        var customerVersion = _cache.GetOrCreate(customerVersionKey, _ => DateTimeOffset.UtcNow.Ticks);
        var customerCacheKey = $"dashboard:customers:v{customerVersion}";
        
        List<Customer>? allCustomers;
        if (!_cache.TryGetValue(customerCacheKey, out allCustomers) || allCustomers == null)
        {
            allCustomers = await _db.Customers.ToListAsync();
            _cache.Set(customerCacheKey, allCustomers, TimeSpan.FromMinutes(2));
        }

        var currentCustomers = allCustomers
            .Where(c => c.CreatedAt >= currentStart && c.CreatedAt <= currentEnd)
            .Count();

        var previousCustomers = allCustomers
            .Where(c => c.CreatedAt >= previousStart && c.CreatedAt < previousEnd)
            .Count();

        var currentRevenue = CalculateTotalRevenue(currentRos);
        var previousRevenue = CalculateTotalRevenue(previousRos);
        var currentRoCount = currentRos.Count;
        var previousRoCount = previousRos.Count;
        var currentAvgRoValue = currentRoCount > 0 ? currentRevenue / currentRoCount : 0;
        var previousAvgRoValue = previousRoCount > 0 ? previousRevenue / previousRoCount : 0;

        return new DashboardMetrics
        {
            TotalRepairOrders = currentRoCount,
            TotalRepairOrdersChange = CalculatePercentageChange(previousRoCount, currentRoCount),
            TotalRevenue = currentRevenue,
            TotalRevenueChange = CalculatePercentageChange(previousRevenue, currentRevenue),
            AvgRoValue = currentAvgRoValue,
            AvgRoValueChange = CalculatePercentageChange(previousAvgRoValue, currentAvgRoValue),
            NewCustomers = currentCustomers,
            NewCustomersChange = CalculatePercentageChange(previousCustomers, currentCustomers)
        };
    }

    public async Task<List<ChartDataPoint>> GetRevenueChartDataAsync(int days = 30)
    {
        var endDate = DateTimeOffset.UtcNow;
        var startDate = endDate.AddDays(-days);

        // Use same cached repair orders as GetMetricsAsync
        var roVersionKey = "dashboard:ro:version";
        var roVersion = _cache.GetOrCreate(roVersionKey, _ => DateTimeOffset.UtcNow.Ticks);
        var roCacheKey = $"dashboard:ros:v{roVersion}";
        
        List<RepairOrder>? allRos;
        if (!_cache.TryGetValue(roCacheKey, out allRos) || allRos == null)
        {
            // If not in cache, load it (should be rare if GetMetricsAsync was called first)
            allRos = await _db.RepairOrders
                .Include(r => r.Jobs)
                    .ThenInclude(j => j.Items)
                .ToListAsync();
            _cache.Set(roCacheKey, allRos, TimeSpan.FromMinutes(2));
        }

        var ros = allRos
            .Where(r => r.OpenedAt >= startDate && r.OpenedAt <= endDate)
            .OrderBy(r => r.OpenedAt)
            .ToList();

        var grouped = ros
            .GroupBy(r => r.OpenedAt.Date)
            .Select(g => new ChartDataPoint
            {
                Date = g.Key,
                Revenue = CalculateTotalRevenue(g.ToList()),
                RoCount = g.Count()
            })
            .OrderBy(d => d.Date)
            .ToList();

        return grouped;
    }

    public async Task<List<ChartDataPoint>> GetCustomerChartDataAsync(int days = 30)
    {
        var endDate = DateTimeOffset.UtcNow;
        var startDate = endDate.AddDays(-days);

        // Use same cached customers as GetMetricsAsync
        var customerVersionKey = "dashboard:customers:version";
        var customerVersion = _cache.GetOrCreate(customerVersionKey, _ => DateTimeOffset.UtcNow.Ticks);
        var customerCacheKey = $"dashboard:customers:v{customerVersion}";
        
        List<Customer>? allCustomers;
        if (!_cache.TryGetValue(customerCacheKey, out allCustomers) || allCustomers == null)
        {
            // If not in cache, load it (should be rare if GetMetricsAsync was called first)
            allCustomers = await _db.Customers.ToListAsync();
            _cache.Set(customerCacheKey, allCustomers, TimeSpan.FromMinutes(2));
        }

        var customers = allCustomers
            .Where(c => c.CreatedAt >= startDate && c.CreatedAt <= endDate)
            .OrderBy(c => c.CreatedAt)
            .ToList();

        var grouped = customers
            .GroupBy(c => c.CreatedAt.Date)
            .Select(g => new ChartDataPoint
            {
                Date = g.Key,
                CustomerCount = g.Count()
            })
            .OrderBy(d => d.Date)
            .ToList();

        return grouped;
    }

    public async Task<List<ChartDataPoint>> GetRoChartDataAsync(int days = 30)
    {
        var endDate = DateTimeOffset.UtcNow;
        var startDate = endDate.AddDays(-days);

        // Use same cached repair orders as GetMetricsAsync (we only need OpenedAt, so full includes are fine)
        var roVersionKey = "dashboard:ro:version";
        var roVersion = _cache.GetOrCreate(roVersionKey, _ => DateTimeOffset.UtcNow.Ticks);
        var roCacheKey = $"dashboard:ros:v{roVersion}";
        
        List<RepairOrder>? allRos;
        if (!_cache.TryGetValue(roCacheKey, out allRos) || allRos == null)
        {
            // If not in cache, load it (should be rare if GetMetricsAsync was called first)
            allRos = await _db.RepairOrders.ToListAsync();
            _cache.Set(roCacheKey, allRos, TimeSpan.FromMinutes(2));
        }

        var ros = allRos
            .Where(r => r.OpenedAt >= startDate && r.OpenedAt <= endDate)
            .OrderBy(r => r.OpenedAt)
            .ToList();

        var grouped = ros
            .GroupBy(r => r.OpenedAt.Date)
            .Select(g => new ChartDataPoint
            {
                Date = g.Key,
                RoCount = g.Count()
            })
            .OrderBy(d => d.Date)
            .ToList();

        return grouped;
    }

    private decimal CalculateTotalRevenue(List<RepairOrder> repairOrders)
    {
        return CalculationHelper.CalculateTotalRevenue(repairOrders);
    }

    private decimal CalculatePercentageChange(decimal previous, decimal current)
    {
        return CalculationHelper.CalculatePercentageChange(previous, current);
    }
}

public class DashboardMetrics
{
    public int TotalRepairOrders { get; set; }
    public decimal TotalRepairOrdersChange { get; set; }
    public decimal TotalRevenue { get; set; }
    public decimal TotalRevenueChange { get; set; }
    public decimal AvgRoValue { get; set; }
    public decimal AvgRoValueChange { get; set; }
    public int NewCustomers { get; set; }
    public decimal NewCustomersChange { get; set; }
}

public class ChartDataPoint
{
    public DateTime Date { get; set; }
    public decimal Revenue { get; set; }
    public int RoCount { get; set; }
    public int CustomerCount { get; set; }
}

