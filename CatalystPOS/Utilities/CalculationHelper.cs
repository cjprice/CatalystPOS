using CatalystPOS.Data;

namespace CatalystPOS.Utilities;

public static class CalculationHelper
{
    public static decimal CalculateTotalRevenue(List<RepairOrder> repairOrders, decimal partsTaxRate = 0.08625m, decimal laborTaxRate = 0m)
    {
        decimal total = 0;

        foreach (var ro in repairOrders)
        {
            var subtotal = ro.Jobs
                .SelectMany(j => j.Items)
                .Sum(i => i.Qty * i.UnitPrice * (1 - (i.Discount ?? 0)));

            var laborSubtotal = ro.Jobs
                .SelectMany(j => j.Items)
                .Where(i => i.Type == RepairOrderItemType.Labor)
                .Sum(i => i.Qty * i.UnitPrice * (1 - (i.Discount ?? 0)));

            var partsSubtotal = ro.Jobs
                .SelectMany(j => j.Items)
                .Where(i => i.Type == RepairOrderItemType.Part)
                .Sum(i => i.Qty * i.UnitPrice * (1 - (i.Discount ?? 0)));

            var laborTax = laborSubtotal * laborTaxRate;
            var partsTax = partsSubtotal * partsTaxRate;
            var totalTax = laborTax + partsTax;

            total += subtotal + totalTax;
        }

        return total;
    }

    public static decimal CalculatePercentageChange(decimal previous, decimal current)
    {
        if (previous == 0) return current > 0 ? 100 : 0;
        return ((current - previous) / previous) * 100;
    }
}

