using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;

namespace CatalystPOS.Auth;

public static class Policies
{
    public const string Staff = "Staff";
    public const string AdvisorOrAbove = "AdvisorOrAbove";
    public const string OwnerOnly = "OwnerOnly";

    public static IServiceCollection AddPosAuthorization(this IServiceCollection services, bool requireAuth = false)
    {
        services.AddAuthorization(options =>
        {
            if (!requireAuth)
            {
                options.FallbackPolicy = null;
                options.DefaultPolicy = new AuthorizationPolicyBuilder()
                    .RequireAssertion(_ => true)
                    .Build();
            }

            options.AddPolicy(Staff, p => p.RequireAssertion(ctx =>
                ctx.User.IsInRole("Owner") || ctx.User.IsInRole("Advisor") || ctx.User.IsInRole("Technician")));
            options.AddPolicy(AdvisorOrAbove, p => p.RequireAssertion(ctx =>
                ctx.User.IsInRole("Owner") || ctx.User.IsInRole("Advisor")));
            options.AddPolicy(OwnerOnly, p => p.RequireRole("Owner"));
        });
        return services;
    }
}



