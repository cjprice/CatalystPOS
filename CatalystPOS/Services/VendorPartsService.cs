using CatalystPOS.Data;
using Microsoft.EntityFrameworkCore;

namespace CatalystPOS.Services;

public class VendorPartsService
{
    private readonly AppDbContext _db;

    public VendorPartsService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<List<VendorPart>> GetVendorPartsByVehicleAsync(int year, string make, string model, string? engine = null)
    {
        // Get active vendors with integration credentials
        var vendors = await _db.Vendors
            .Where(v => v.IsActive && 
                   (!string.IsNullOrEmpty(v.NexpartNexLinkLogin) || 
                    !string.IsNullOrEmpty(v.MyPlace4PartsSellerId)))
            .ToListAsync();

        var vendorParts = new List<VendorPart>();

        // Generate mock parts for each vendor
        foreach (var vendor in vendors)
        {
            var mockParts = GenerateMockPartsForVendor(vendor, year, make, model, engine);
            vendorParts.AddRange(mockParts);
        }

        return vendorParts.OrderBy(p => p.VendorName).ThenBy(p => p.PartNumber).ToList();
    }

    private List<VendorPart> GenerateMockPartsForVendor(Vendor vendor, int year, string make, string model, string? engine)
    {
        var parts = new List<VendorPart>();
        var random = new Random(vendor.Id.GetHashCode());

        // Generate 5-10 mock parts per vendor
        var partCount = 5 + random.Next(6);

        var partTypes = new[] { "Brake Pad", "Oil Filter", "Air Filter", "Spark Plug", "Battery", "Alternator", "Starter", "Water Pump", "Thermostat", "Radiator", "Shock Absorber", "Strut", "Tire", "Wheel Bearing", "CV Axle" };
        var brands = new[] { "ACDelco", "Bosch", "Denso", "Motorcraft", "NGK", "Fram", "Wix", "Moog", "Monroe", "KYB" };

        for (int i = 0; i < partCount; i++)
        {
            var partType = partTypes[random.Next(partTypes.Length)];
            var brand = brands[random.Next(brands.Length)];
            var partNumber = $"{brand.Substring(0, 3).ToUpper()}-{year % 100}{random.Next(1000, 9999)}";
            var cost = Math.Round(10 + random.NextDouble() * 200, 2);
            var availability = (VendorPartAvailability)random.Next(3);

            parts.Add(new VendorPart
            {
                VendorId = vendor.Id,
                VendorName = vendor.Name,
                PartNumber = partNumber,
                Brand = brand,
                Description = $"{brand} {partType} - {year} {make} {model}",
                Cost = (decimal)cost,
                Availability = availability,
                EstimatedDeliveryDays = availability == VendorPartAvailability.InStock ? 1 : 
                                       availability == VendorPartAvailability.LimitedStock ? 3 : 7
            });
        }

        return parts;
    }
}

public class VendorPart
{
    public long VendorId { get; set; }
    public string VendorName { get; set; } = string.Empty;
    public string PartNumber { get; set; } = string.Empty;
    public string Brand { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Cost { get; set; }
    public VendorPartAvailability Availability { get; set; }
    public int EstimatedDeliveryDays { get; set; }
}

public enum VendorPartAvailability
{
    InStock,
    LimitedStock,
    SpecialOrder
}

