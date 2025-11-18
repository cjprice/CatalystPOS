namespace CatalystPOS.Models;

public enum PricingMethod
{
    Multiplier,
    GrossProfit,
    Markup
}

public enum MarkupType
{
    Simple,
    Compound
}

public class PricingTierModel
{
    public decimal StartPrice { get; set; }
    public decimal? EndPrice { get; set; }
    public decimal? Multiplier { get; set; }
    public decimal? GrossProfitPercent { get; set; }
    public decimal? MarkupPercent { get; set; }
}

public class PricingMatrixModel
{
    public string Name { get; set; } = string.Empty;
    public PricingMethod PricingMethod { get; set; }
    public MarkupType MarkupType { get; set; }
    public List<PricingTierModel> Tiers { get; set; } = new();
}

