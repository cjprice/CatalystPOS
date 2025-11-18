using System.Text.Json;

namespace CatalystPOS.Services;

public class VinDecoderService
{
    private readonly HttpClient _httpClient;

    public VinDecoderService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public bool ValidateVinChecksum(string vin)
    {
        if (string.IsNullOrWhiteSpace(vin) || vin.Length != 17)
        {
            return false;
        }

        vin = vin.ToUpper();
        
        // VIN checksum validation (position 9 is the check digit)
        int[] weights = { 8, 7, 6, 5, 4, 3, 2, 10, 0, 9, 8, 7, 6, 5, 4, 3, 2 };
        int[] values = new int[17];
        
        for (int i = 0; i < 17; i++)
        {
            char c = vin[i];
            if (char.IsDigit(c))
            {
                values[i] = c - '0';
            }
            else if (c >= 'A' && c <= 'I')
            {
                values[i] = c - 'A' + 1;
            }
            else if (c >= 'J' && c <= 'R')
            {
                values[i] = c - 'J' + 1;
            }
            else if (c >= 'S' && c <= 'Z')
            {
                values[i] = c - 'S' + 2;
            }
            else
            {
                return false; // Invalid character
            }
        }
        
        int sum = 0;
        for (int i = 0; i < 17; i++)
        {
            sum += values[i] * weights[i];
        }
        
        int checkDigit = sum % 11;
        char expectedCheckDigit = checkDigit == 10 ? 'X' : (char)('0' + checkDigit);
        
        return vin[8] == expectedCheckDigit;
    }

    public async Task<VinDecodeResult?> DecodeVinAsync(string vin)
    {
        if (string.IsNullOrWhiteSpace(vin) || vin.Length != 17)
        {
            return null;
        }
        
        if (!ValidateVinChecksum(vin))
        {
            return null;
        }

        try
        {
            // Use NHTSA VIN Decoder API
            var url = $"https://vpic.nhtsa.dot.gov/api/vehicles/decodevin/{vin}?format=json";
            var response = await _httpClient.GetAsync(url);
            
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            var json = await response.Content.ReadAsStringAsync();
            var result = JsonSerializer.Deserialize<NhtsaResponse>(json, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            if (result?.Results == null || result.Results.Length == 0)
            {
                return null;
            }

            var decodeResult = new VinDecodeResult();
            
            foreach (var item in result.Results)
            {
                if (string.IsNullOrWhiteSpace(item.Value) || item.Value == "Not Applicable")
                {
                    continue;
                }

                switch (item.Variable?.ToLower())
                {
                    case "make":
                        decodeResult.Make = item.Value;
                        break;
                    case "model":
                        decodeResult.Model = item.Value;
                        break;
                    case "model year":
                        if (int.TryParse(item.Value, out var year))
                        {
                            decodeResult.Year = year;
                        }
                        break;
                    case "trim":
                        decodeResult.Trim = item.Value;
                        break;
                    case "body class":
                        decodeResult.BodyType = item.Value;
                        break;
                    case "engine configuration":
                        decodeResult.EngineConfiguration = item.Value;
                        break;
                    case "engine cylinders":
                        decodeResult.EngineCylinders = item.Value;
                        break;
                    case "displacement (l)":
                        if (decimal.TryParse(item.Value, out var displacement))
                        {
                            decodeResult.EngineSize = displacement;
                        }
                        break;
                    case "engine model":
                        decodeResult.EngineModel = item.Value;
                        break;
                    case "drive type":
                        decodeResult.DriveType = item.Value;
                        break;
                    case "transmission style":
                        decodeResult.Transmission = item.Value;
                        break;
                    case "fuel type - primary":
                        decodeResult.FuelType = item.Value;
                        break;
                    case "gvwr":
                        decodeResult.GVWR = item.Value;
                        break;
                    case "plant country":
                        decodeResult.PlantCountry = item.Value;
                        break;
                    case "manufacturer name":
                        decodeResult.ManufacturerName = item.Value;
                        break;
                    case "series":
                        decodeResult.Series = item.Value;
                        break;
                    case "vehicle type":
                        decodeResult.VehicleType = item.Value;
                        break;
                    case "doors":
                        decodeResult.Doors = item.Value;
                        break;
                    case "bed type":
                        decodeResult.BedType = item.Value;
                        break;
                    case "cab type":
                        decodeResult.CabType = item.Value;
                        break;
                }
            }

            return decodeResult;
        }
        catch
        {
            return null;
        }
    }
}

public class VinDecodeResult
{
    public string? Make { get; set; }
    public string? Model { get; set; }
    public int? Year { get; set; }
    public string? Trim { get; set; }
    public string? BodyType { get; set; }
    public string? EngineConfiguration { get; set; }
    public string? EngineCylinders { get; set; }
    public decimal? EngineSize { get; set; }
    public string? EngineModel { get; set; }
    public string? DriveType { get; set; }
    public string? Transmission { get; set; }
    public string? FuelType { get; set; }
    public string? GVWR { get; set; }
    public string? PlantCountry { get; set; }
    public string? ManufacturerName { get; set; }
    public string? Series { get; set; }
    public string? VehicleType { get; set; }
    public string? Doors { get; set; }
    public string? BedType { get; set; }
    public string? CabType { get; set; }
}

public class NhtsaResponse
{
    public NhtsaResult[]? Results { get; set; }
}

public class NhtsaResult
{
    public string? Variable { get; set; }
    public string? Value { get; set; }
}

