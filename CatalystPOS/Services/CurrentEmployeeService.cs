using CatalystPOS.Data;
using Microsoft.Extensions.DependencyInjection;

namespace CatalystPOS.Services;

public class CurrentEmployeeService
{
    private readonly IServiceProvider _serviceProvider;

    public CurrentEmployeeService(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    public long? CurrentEmployeeId
    {
        get
        {
            using var scope = _serviceProvider.CreateScope();
            var authService = scope.ServiceProvider.GetRequiredService<AuthService>();
            return authService.GetCurrentEmployeeId();
        }
    }

    public async Task<Employee?> GetCurrentEmployeeAsync()
    {
        using var scope = _serviceProvider.CreateScope();
        var authService = scope.ServiceProvider.GetRequiredService<AuthService>();
        return await authService.GetCurrentEmployeeAsync();
    }
}

