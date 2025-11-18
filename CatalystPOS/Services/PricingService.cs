using CatalystPOS.Models;
using System.Text.Json;

namespace CatalystPOS.Services;

public class PricingService
{
    private readonly SettingsService _settingsService;

    public PricingService(SettingsService settingsService)
    {
        _settingsService = settingsService;
    }

    public async Task<decimal> CalculateRetailFromCostAsync(decimal cost, PricingMatrixModel? matrix = null)
    {
        if (cost <= 0) return 0;

        try
        {
            if (matrix == null)
            {
                matrix = await GetPricingMatrixFromSettingsAsync();
            }

            if (matrix == null)
            {
                return cost * 1.5m; // Fallback
            }

            decimal? retailPrice = null;

            if (matrix.PricingMethod == PricingMethod.Multiplier)
            {
                var tier = matrix.Tiers.FirstOrDefault(t => 
                    cost >= t.StartPrice && 
                    (t.EndPrice == null || cost <= t.EndPrice.Value));
                
                if (tier != null && tier.Multiplier.HasValue)
                {
                    retailPrice = cost * tier.Multiplier.Value;
                }
            }
            else if (matrix.PricingMethod == PricingMethod.GrossProfit)
            {
                var tier = matrix.Tiers.FirstOrDefault(t => 
                    cost >= t.StartPrice && 
                    (t.EndPrice == null || cost <= t.EndPrice.Value));
                
                if (tier != null && tier.GrossProfitPercent.HasValue)
                {
                    var gp = tier.GrossProfitPercent.Value / 100;
                    if (gp < 1 && gp >= 0)
                    {
                        retailPrice = cost / (1 - gp);
                    }
                }
            }
            else if (matrix.PricingMethod == PricingMethod.Markup)
            {
                if (matrix.MarkupType == MarkupType.Simple)
                {
                    var tier = matrix.Tiers.FirstOrDefault(t => 
                        cost >= t.StartPrice && 
                        (t.EndPrice == null || cost <= t.EndPrice.Value));
                    
                    if (tier != null && tier.MarkupPercent.HasValue)
                    {
                        retailPrice = cost * (1 + tier.MarkupPercent.Value / 100);
                    }
                }
                else
                {
                    var applicableTiers = matrix.Tiers.Where(t => 
                        cost >= t.StartPrice && 
                        (t.EndPrice == null || cost <= t.EndPrice.Value)).ToList();
                    
                    if (applicableTiers.Any())
                    {
                        retailPrice = cost;
                        foreach (var tier in applicableTiers)
                        {
                            if (tier.MarkupPercent.HasValue)
                            {
                                retailPrice = retailPrice.Value * (1 + tier.MarkupPercent.Value / 100);
                            }
                        }
                    }
                }
            }

            if (retailPrice.HasValue)
            {
                return Math.Round(retailPrice.Value, 2, MidpointRounding.AwayFromZero);
            }
        }
        catch
        {
            // Fallback to simple multiplier
        }

        return cost * 1.5m;
    }

    public static List<PricingMatrixModel> GetDefaultPricingMatrix()
    {
        return new List<PricingMatrixModel>
        {
            new PricingMatrixModel
            {
                Name = "Default",
                PricingMethod = PricingMethod.Multiplier,
                Tiers = new List<PricingTierModel>
                {
                    new PricingTierModel { StartPrice = 0, EndPrice = null, Multiplier = 1.5m }
                }
            }
        };
    }

    public async Task<PricingMatrixModel?> GetPricingMatrixFromSettingsAsync()
    {
        try
        {
            var matricesJson = await _settingsService.GetValueAsync("PricingMatrices");
            
            if (string.IsNullOrEmpty(matricesJson))
            {
                return GetDefaultPricingMatrix().FirstOrDefault();
            }

            try
            {
                var options = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                };
                
                var deserialized = JsonSerializer.Deserialize<List<PricingMatrixModel>>(matricesJson, options);
                var matrices = deserialized ?? GetDefaultPricingMatrix();
                if (!matrices.Any())
                {
                    matrices = GetDefaultPricingMatrix();
                }
                
                return matrices.FirstOrDefault();
            }
            catch
            {
                return GetDefaultPricingMatrix().FirstOrDefault();
            }
        }
        catch
        {
            return GetDefaultPricingMatrix().FirstOrDefault();
        }
    }
}

