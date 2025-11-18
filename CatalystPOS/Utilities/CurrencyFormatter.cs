namespace CatalystPOS.Utilities;

public static class CurrencyFormatter
{
    public static string FormatCurrency(decimal value, bool abbreviate = true)
    {
        if (!abbreviate)
        {
            return $"${value:F2}";
        }
        
        if (value >= 1000000)
        {
            return $"${(value / 1000000):F2}M";
        }
        else if (value >= 1000)
        {
            return $"${(value / 1000):F1}K";
        }
        else
        {
            return $"${value:F2}";
        }
    }
}

