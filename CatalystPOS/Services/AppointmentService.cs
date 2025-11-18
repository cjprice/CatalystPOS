using CatalystPOS.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace CatalystPOS.Services;

public class AppointmentService
{
    private readonly AppDbContext _db;
    private readonly IMemoryCache _cache;

    public AppointmentService(AppDbContext db, IMemoryCache cache)
    {
        _db = db;
        _cache = cache;
    }

    public async Task<List<Appointment>> GetAppointmentsAsync(DateTimeOffset? startDate = null, DateTimeOffset? endDate = null)
    {
        var versionKey = "appointments:version";
        var currentVersion = _cache.GetOrCreate(versionKey, _ => DateTimeOffset.UtcNow.Ticks);
        
        var cacheKey = $"appointments:v{currentVersion}:start:{startDate?.ToString("yyyy-MM-dd") ?? "all"}:end:{endDate?.ToString("yyyy-MM-dd") ?? "all"}";
        if (_cache.TryGetValue(cacheKey, out List<Appointment>? cachedAppointments))
        {
            return cachedAppointments!;
        }

        var allAppointments = await _db.Appointments
            .Include(a => a.Customer)
            .Include(a => a.Vehicle)
            .Include(a => a.RepairOrder)
            .Include(a => a.Employee)
            .ToListAsync();

        var filtered = allAppointments.AsQueryable();

        if (startDate.HasValue)
        {
            filtered = filtered.Where(a => a.StartDateTime >= startDate.Value);
        }

        if (endDate.HasValue)
        {
            filtered = filtered.Where(a => a.StartDateTime < endDate.Value);
        }

        var result = filtered.OrderBy(a => a.StartDateTime).ToList();
        
        _cache.Set(cacheKey, result, TimeSpan.FromSeconds(30));
        return result;
    }

    public async Task<Appointment?> GetByIdAsync(long id)
    {
        return await _db.Appointments
            .Include(a => a.Customer)
            .Include(a => a.Vehicle)
            .Include(a => a.RepairOrder)
            .Include(a => a.Employee)
            .FirstOrDefaultAsync(a => a.Id == id);
    }

    public async Task<Appointment> CreateAsync(Appointment appointment)
    {
        appointment.CreatedAt = DateTimeOffset.UtcNow;
        appointment.UpdatedAt = DateTimeOffset.UtcNow;
        _db.Appointments.Add(appointment);
        await _db.SaveChangesAsync();
        
        InvalidateAppointmentCache();
        return appointment;
    }

    public async Task UpdateAsync(Appointment appointment)
    {
        appointment.UpdatedAt = DateTimeOffset.UtcNow;
        _db.Appointments.Update(appointment);
        await _db.SaveChangesAsync();
        
        InvalidateAppointmentCache();
    }

    public async Task DeleteAsync(long id)
    {
        var appointment = await _db.Appointments.FindAsync(id);
        if (appointment != null)
        {
            _db.Appointments.Remove(appointment);
            await _db.SaveChangesAsync();
            
            InvalidateAppointmentCache();
        }
    }
    
    private void InvalidateAppointmentCache()
    {
        _cache.Set("appointments:version", DateTimeOffset.UtcNow.Ticks);
    }
}

