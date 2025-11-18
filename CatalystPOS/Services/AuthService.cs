using System.Security.Claims;
using CatalystPOS.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace CatalystPOS.Services;

public class AuthService
{
    private readonly AppDbContext _db;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IMemoryCache _cache;

    public AuthService(AppDbContext db, IHttpContextAccessor httpContextAccessor, IMemoryCache cache)
    {
        _db = db;
        _httpContextAccessor = httpContextAccessor;
        _cache = cache;
    }

    public async Task<bool> LoginAsync(string email, string password)
    {
        // Case-insensitive email lookup - load all and filter in memory for SQLite compatibility
        var emailLower = email?.ToLowerInvariant().Trim() ?? string.Empty;
        
        var allEmployees = await _db.Employees.ToListAsync();
        var employees = allEmployees.Where(e => e.IsActive).ToList();
        
        var employeeMatch = employees.FirstOrDefault(e => 
            e.Email?.ToLowerInvariant().Trim() == emailLower);

        if (employeeMatch == null)
        {
            return false;
        }

        // Reload employee from tracked context to ensure changes are saved
        var employee = await _db.Employees.FindAsync(employeeMatch.Id);
        if (employee == null)
        {
            return false;
        }

        // If no password hash exists, set default password "password"
        if (string.IsNullOrEmpty(employee.PasswordHash))
        {
            employee.PasswordHash = BCrypt.Net.BCrypt.HashPassword("password");
            await _db.SaveChangesAsync();
        }

        // Verify password
        try
        {
            var isValid = BCrypt.Net.BCrypt.Verify(password, employee.PasswordHash);
            if (!isValid)
                return false;
        }
        catch
        {
            return false;
        }

        // Create claims
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, employee.Id.ToString()),
            new Claim(ClaimTypes.Name, $"{employee.FirstName} {employee.LastName}"),
            new Claim(ClaimTypes.Email, employee.Email),
        };

        if (employee.Role.HasValue)
        {
            claims.Add(new Claim(ClaimTypes.Role, employee.Role.Value.ToString()));
        }

        var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var authProperties = new AuthenticationProperties
        {
            IsPersistent = true,
            ExpiresUtc = DateTimeOffset.UtcNow.AddMinutes(15) // Match cookie expiration
        };

        var httpContext = _httpContextAccessor.HttpContext;
        if (httpContext != null)
        {
            await httpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(claimsIdentity),
                authProperties);
        }

        return true;
    }

    public async Task LogoutAsync()
    {
        var httpContext = _httpContextAccessor.HttpContext;
        if (httpContext != null)
        {
            await httpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        }
    }

    public long? GetCurrentEmployeeId()
    {
        var httpContext = _httpContextAccessor.HttpContext;
        if (httpContext?.User?.Identity?.IsAuthenticated == true)
        {
            var userIdClaim = httpContext.User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim != null && long.TryParse(userIdClaim.Value, out var employeeId))
            {
                return employeeId;
            }
        }
        return null;
    }

    public async Task<Employee?> GetCurrentEmployeeAsync()
    {
        var employeeId = GetCurrentEmployeeId();
        if (!employeeId.HasValue)
        {
            return null;
        }

        var cacheKey = $"employee:{employeeId.Value}";
        if (_cache.TryGetValue(cacheKey, out Employee? cachedEmployee))
        {
            return cachedEmployee;
        }

        var employee = await _db.Employees.FindAsync(employeeId.Value);
        if (employee != null)
        {
            _cache.Set(cacheKey, employee, TimeSpan.FromMinutes(5));
        }
        
        return employee;
    }
}

