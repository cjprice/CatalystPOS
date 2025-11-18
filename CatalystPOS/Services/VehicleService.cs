using CatalystPOS.Data;
using Microsoft.EntityFrameworkCore;

namespace CatalystPOS.Services;

public class VehicleService
{
    private readonly AppDbContext _db;
    private readonly VinDecoderService _vinDecoder;

    public VehicleService(AppDbContext db, VinDecoderService vinDecoder)
    {
        _db = db;
        _vinDecoder = vinDecoder;
    }

    public async Task<List<Vehicle>> GetAllAsync()
    {
        return await _db.Vehicles
            .Include(v => v.Customer)
            .Include(v => v.VinData)
            .OrderBy(v => v.Make)
            .ThenBy(v => v.Model)
            .ToListAsync();
    }

    public async Task<Vehicle?> GetByIdAsync(long id)
    {
        return await _db.Vehicles
            .Include(v => v.Customer)
            .Include(v => v.VinData)
            .FirstOrDefaultAsync(v => v.Id == id);
    }

    public async Task<bool> VinExistsAsync(string vin, long? excludeVehicleId = null)
    {
        if (string.IsNullOrWhiteSpace(vin))
        {
            return false;
        }
        
        var normalizedVin = vin.ToUpper().Replace(" ", "").Replace("-", "");
        var query = _db.Vehicles.Where(v => v.Vin != null && v.Vin.ToUpper().Replace(" ", "").Replace("-", "") == normalizedVin);
        
        if (excludeVehicleId.HasValue)
        {
            query = query.Where(v => v.Id != excludeVehicleId.Value);
        }
        
        return await query.AnyAsync();
    }

    public async Task<Vehicle> CreateAsync(Vehicle vehicle)
    {
        _db.Vehicles.Add(vehicle);
        await _db.SaveChangesAsync();
        
        // Decode VIN if provided
        if (!string.IsNullOrWhiteSpace(vehicle.Vin) && vehicle.Vin.Length == 17)
        {
            await DecodeAndSaveVinAsync(vehicle);
        }
        
        return vehicle;
    }

    public async Task UpdateAsync(Vehicle vehicle)
    {
        // Check if VIN changed
        var existingVehicle = await _db.Vehicles
            .Include(v => v.VinData)
            .FirstOrDefaultAsync(v => v.Id == vehicle.Id);
        
        if (existingVehicle != null)
        {
            var vinChanged = existingVehicle.Vin != vehicle.Vin;
            
            // Update vehicle properties
            existingVehicle.Vin = vehicle.Vin;
            existingVehicle.Year = vehicle.Year;
            existingVehicle.Make = vehicle.Make;
            existingVehicle.Model = vehicle.Model;
            existingVehicle.Trim = vehicle.Trim;
            existingVehicle.Mileage = vehicle.Mileage;
            existingVehicle.Plate = vehicle.Plate;
            
            _db.Vehicles.Update(existingVehicle);
            await _db.SaveChangesAsync();
            
            // Decode VIN if it changed or if no decoded data exists
            if ((vinChanged || existingVehicle.VinData == null) && 
                !string.IsNullOrWhiteSpace(existingVehicle.Vin) && 
                existingVehicle.Vin.Length == 17)
            {
                // Remove old VIN data if exists
                if (existingVehicle.VinData != null)
                {
                    _db.VehicleVinData.Remove(existingVehicle.VinData);
                    await _db.SaveChangesAsync();
                }
                
                await DecodeAndSaveVinAsync(existingVehicle);
            }
        }
        else
        {
            _db.Vehicles.Update(vehicle);
            await _db.SaveChangesAsync();
        }
    }

    private async Task DecodeAndSaveVinAsync(Vehicle vehicle)
    {
        var decodedResult = await _vinDecoder.DecodeVinAsync(vehicle.Vin);
        
        if (decodedResult != null)
        {
            var vinData = new VehicleVinData
            {
                VehicleId = vehicle.Id,
                Make = decodedResult.Make,
                Model = decodedResult.Model,
                Year = decodedResult.Year,
                Trim = decodedResult.Trim,
                BodyType = decodedResult.BodyType,
                EngineConfiguration = decodedResult.EngineConfiguration,
                EngineCylinders = decodedResult.EngineCylinders,
                EngineSize = decodedResult.EngineSize,
                EngineModel = decodedResult.EngineModel,
                DriveType = decodedResult.DriveType,
                Transmission = decodedResult.Transmission,
                FuelType = decodedResult.FuelType,
                GVWR = decodedResult.GVWR,
                PlantCountry = decodedResult.PlantCountry,
                ManufacturerName = decodedResult.ManufacturerName,
                Series = decodedResult.Series,
                VehicleType = decodedResult.VehicleType,
                Doors = decodedResult.Doors,
                BedType = decodedResult.BedType,
                CabType = decodedResult.CabType,
                DecodedAt = DateTimeOffset.UtcNow
            };
            
            _db.VehicleVinData.Add(vinData);
            await _db.SaveChangesAsync();
        }
    }

    public async Task DeleteAsync(long vehicleId)
    {
        var vehicle = await _db.Vehicles.FindAsync(vehicleId);
        if (vehicle != null)
        {
            _db.Vehicles.Remove(vehicle);
            await _db.SaveChangesAsync();
        }
    }

    public async Task TransferRepairOrdersAsync(long fromVehicleId, long toVehicleId)
    {
        var repairOrders = await _db.RepairOrders
            .Where(ro => ro.VehicleId == fromVehicleId)
            .ToListAsync();
        
        foreach (var ro in repairOrders)
        {
            ro.VehicleId = toVehicleId;
        }
        
        await _db.SaveChangesAsync();
    }
}

