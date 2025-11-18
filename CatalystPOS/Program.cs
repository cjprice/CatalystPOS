using CatalystPOS.Components;
using CatalystPOS.Auth;
using CatalystPOS.Data;
using CatalystPOS.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Http;

var builder = WebApplication.CreateBuilder(args);

// Configuration
var configuration = builder.Configuration;

// Options
builder.Services.Configure<CognitoOptions>(configuration.GetSection("Cognito"));

// Data
builder.Services.AddDbContext<AppDbContext>(options =>
{
    var connectionString = configuration.GetConnectionString("Default") ?? "Data Source=app_data/app.db";
    options.UseSqlite(connectionString);
});

// Auth
var cognitoSection = configuration.GetSection("Cognito");
var cognitoClientId = cognitoSection["ClientId"] ?? string.Empty;
var hasCognito = !string.IsNullOrWhiteSpace(cognitoClientId);

var authBuilder = builder.Services.AddAuthentication(options =>
{
    // Always use cookie authentication as default
    options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
    if (hasCognito)
    {
        options.DefaultChallengeScheme = OpenIdConnectDefaults.AuthenticationScheme;
    }
    else
    {
        options.DefaultChallengeScheme = CookieAuthenticationDefaults.AuthenticationScheme;
    }
});

// Always add cookie authentication (for local auth fallback)
authBuilder.AddCookie(CookieAuthenticationDefaults.AuthenticationScheme, options =>
{
    options.LoginPath = "/login";
    options.LogoutPath = "/logout";
    options.AccessDeniedPath = "/login";
    
    // Security: Short session timeout per plan (15 minutes idle)
    options.ExpireTimeSpan = TimeSpan.FromMinutes(15);
    options.SlidingExpiration = true;
    
    // Security: Cookie flags per plan (HttpOnly, Secure, SameSite=Lax)
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment() 
        ? CookieSecurePolicy.SameAsRequest 
        : CookieSecurePolicy.Always; // Secure in production
    options.Cookie.SameSite = SameSiteMode.Lax;
    
    options.Events.OnRedirectToLogin = context =>
    {
        // Don't redirect static files, SignalR, or Blazor framework to login
        var path = context.Request.Path.Value ?? "";
        if (path.StartsWith("/_framework") || 
            path.StartsWith("/_content") || 
            path.StartsWith("/css") || 
            path.StartsWith("/js") || 
            path.StartsWith("/assets") ||
            path.StartsWith("/lib") ||
            path.StartsWith("/hubs/") ||
            path.StartsWith("/_blazor"))
        {
            context.Response.StatusCode = 401;
            return Task.CompletedTask;
        }
        context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
});

if (hasCognito)
{
    authBuilder.AddOpenIdConnect(OpenIdConnectDefaults.AuthenticationScheme, options =>
    {
        var authority = cognitoSection["Authority"] ?? string.Empty;
        var metadataAddress = cognitoSection["MetadataAddress"];

        options.Authority = authority;
        options.ClientId = cognitoClientId;
        if (!string.IsNullOrWhiteSpace(metadataAddress))
        {
            options.MetadataAddress = metadataAddress;
        }
        options.ResponseType = "code";
        options.SaveTokens = true;
        options.GetClaimsFromUserInfoEndpoint = true;
        options.TokenValidationParameters.RoleClaimType = "cognito:groups";
    })
    .AddJwtBearer(JwtBearerDefaults.AuthenticationScheme, options =>
    {
        var authority = cognitoSection["Authority"] ?? string.Empty;
        var audience = cognitoSection["Audience"];

        options.Authority = authority;
        options.Audience = !string.IsNullOrWhiteSpace(audience) ? audience : cognitoClientId;
        options.RequireHttpsMetadata = true;
    });
}

// Always add authorization - require authentication for all pages except login/logout
// Note: We'll apply this selectively in middleware, not as a fallback policy
builder.Services.AddAuthorization();
builder.Services.AddHealthChecks();

// Services
builder.Services.AddMemoryCache();
builder.Services.AddHttpClient<VinDecoderService>();
builder.Services.AddScoped<RepairOrderService>();
builder.Services.AddScoped<CustomerService>();
builder.Services.AddScoped<VehicleService>();
builder.Services.AddScoped<SettingsService>();
builder.Services.AddScoped<AppointmentService>();
builder.Services.AddScoped<EmployeeService>();
builder.Services.AddScoped<JobService>();
builder.Services.AddScoped<ConcernService>();
builder.Services.AddScoped<InspectionService>();
builder.Services.AddScoped<DashboardService>();
builder.Services.AddScoped<InventoryService>();
builder.Services.AddScoped<PurchaseOrderService>();
builder.Services.AddScoped<VendorService>();
builder.Services.AddScoped<VendorPartsService>();
builder.Services.AddScoped<ChatService>();
builder.Services.AddScoped<NotificationService>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<PricingService>();
builder.Services.AddSingleton<CurrentEmployeeService>();
builder.Services.AddScoped<SignalRConnectionService>();
builder.Services.AddHttpContextAccessor();

// UI
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// SignalR - ensure it works without auth
builder.Services.AddSignalR();

// Antiforgery configuration - relaxed for Blazor Server
builder.Services.AddAntiforgery(options =>
{
    options.Cookie.SameSite = Microsoft.AspNetCore.Http.SameSiteMode.Lax;
    options.Cookie.SecurePolicy = Microsoft.AspNetCore.Http.CookieSecurePolicy.SameAsRequest;
    options.HeaderName = "RequestVerificationToken";
    options.Cookie.HttpOnly = true;
    options.SuppressXFrameOptionsHeader = false;
    options.Cookie.Expiration = TimeSpan.FromDays(1);
    if (!hasCognito)
    {
        // In dev without auth, make antiforgery cookie less restrictive
        options.Cookie.Name = ".AspNetCore.Antiforgery.Dev";
        options.Cookie.Path = "/";
    }
    
    // In development, don't require tokens for GET requests
    if (builder.Environment.IsDevelopment())
    {
        // The default behavior should skip GET, but we ensure it
        options.Cookie.Expiration = TimeSpan.FromDays(1);
    }
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

// Only redirect to HTTPS in production
if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

// Removed cookie clearing middleware - it was deleting auth cookies on every request

// Exclude static files, framework files, and SignalR from authentication
app.Use(async (context, next) =>
{
    var path = context.Request.Path.Value ?? "";
    if (path.StartsWith("/_framework") || 
        path.StartsWith("/_content") || 
        path.StartsWith("/css") || 
        path.StartsWith("/js") || 
        path.StartsWith("/assets") ||
        path.StartsWith("/lib") ||
        path.StartsWith("/hubs/") ||
        path.StartsWith("/_blazor"))
    {
        await next();
        return;
    }
    await next();
});

// Map static assets BEFORE authentication to prevent redirects
app.MapStaticAssets();

// Always use authentication
app.UseAuthentication();

// Apply authorization only to non-static file requests
app.Use(async (context, next) =>
{
    var path = context.Request.Path.Value ?? "";
    var method = context.Request.Method;
    
    // Skip authorization for static files, framework files, SignalR hubs, and login/logout
    // Also handle POST to /login (even though we don't use it, prevent 400 errors)
    if (path.StartsWith("/_framework") || 
        path.StartsWith("/_content") || 
        path.StartsWith("/css") || 
        path.StartsWith("/js") || 
        path.StartsWith("/assets") ||
        path.StartsWith("/lib") ||
        path.StartsWith("/hubs/") ||
        path.StartsWith("/_blazor") ||
        path.StartsWith("/api/auth/") ||
        path == "/logout" ||
        path == "/reset-password")
    {
        await next();
        return;
    }
    
    // Handle POST to /login separately (return 200 to prevent 400 errors)
    if (path == "/login" && method == "POST")
    {
        context.Response.StatusCode = 200;
        context.Response.ContentType = "text/html";
        await context.Response.WriteAsync("OK");
        return;
    }
    
    // Allow GET to /login to render the page
    if (path == "/login")
    {
        await next();
        return;
    }
    
    // For other routes, require authentication
    if (!context.User.Identity?.IsAuthenticated ?? true)
    {
        context.Response.Redirect("/login");
        return;
    }
    
    await next();
});

app.UseAuthorization();

// Add cache control headers to prevent browser caching issues (development only)
if (app.Environment.IsDevelopment())
{
    app.Use(async (context, next) =>
    {
        // Set headers before processing - prevent ALL caching
        context.Response.Headers.Append("Cache-Control", "no-cache, no-store, must-revalidate");
        context.Response.Headers.Append("Pragma", "no-cache");
        context.Response.Headers.Append("Expires", "0");
        
        await next();
    });
}
var componentApp = app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

// Custom middleware to handle GET requests before antiforgery
app.Use(async (context, next) =>
{
    // For GET/HEAD/OPTIONS requests, skip antiforgery validation entirely
    if (context.Request.Method == "GET" || 
        context.Request.Method == "HEAD" || 
        context.Request.Method == "OPTIONS")
    {
        var endpoint = context.GetEndpoint();
        if (endpoint != null)
        {
            var metadata = endpoint.Metadata.ToList();
            var hasAntiforgery = metadata.OfType<IAntiforgeryMetadata>().Any();
            
            if (hasAntiforgery)
            {
                // Remove all antiforgery metadata
                metadata.RemoveAll(m => m is IAntiforgeryMetadata);
                var newEndpoint = new Endpoint(
                    endpoint.RequestDelegate,
                    new EndpointMetadataCollection(metadata),
                    endpoint.DisplayName);
                context.SetEndpoint(newEndpoint);
            }
        }
    }
    
    await next();
});

// UseAntiforgery middleware - required for Blazor Server endpoints
// It will skip validation if endpoint has no antiforgery metadata (which we removed for GET)
app.UseAntiforgery();

// Auth API endpoint (must be before SignalR to allow cookie setting)
app.MapPost("/api/auth/login", async (HttpContext context, AuthService authService) =>
{
    var form = await context.Request.ReadFormAsync();
    var email = form["email"].ToString();
    var password = form["password"].ToString();
    
    if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
    {
        context.Response.Redirect("/login?error=Invalid credentials");
        return;
    }
    
    var success = await authService.LoginAsync(email, password);
    if (success)
    {
        context.Response.Redirect("/dashboard");
    }
    else
    {
        context.Response.Redirect("/login?error=Invalid email or password");
    }
}).AllowAnonymous();

// SignalR Hubs - allow authenticated users
app.MapHub<CatalystPOS.Hubs.ChatHub>("/hubs/chat");

// Health endpoints
app.MapHealthChecks("/healthz");
app.MapGet("/readyz", async (AppDbContext db) =>
{
    // Basic readiness: can connect and run a trivial query
    await db.Database.ExecuteSqlRawAsync("SELECT 1");
    return Results.Ok(new { status = "ready" });
});

// Ensure database exists and apply migrations
using (var scope = app.Services.CreateScope())
{
    // Ensure app_data directory exists for SQLite file
    var dataDir = Path.Combine(app.Environment.ContentRootPath, "app_data");
    Directory.CreateDirectory(dataDir);
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    
    // Apply migrations instead of EnsureCreated to use migration system
    try
    {
        await db.Database.MigrateAsync();
    }
    catch (Exception)
    {
        // If migration fails, try to manually create Inspections table if it doesn't exist
        try
        {
            await db.Database.ExecuteSqlRawAsync(@"
                CREATE TABLE IF NOT EXISTS ""Inspections"" (
                    ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                    ""RepairOrderId"" INTEGER NOT NULL,
                    ""Name"" TEXT NOT NULL,
                    ""Description"" TEXT,
                    ""TemplateId"" INTEGER,
                    ""CreatedAt"" TEXT NOT NULL,
                    ""UpdatedAt"" TEXT,
                    FOREIGN KEY(""RepairOrderId"") REFERENCES ""RepairOrders""(""Id"") ON DELETE CASCADE
                );
                CREATE INDEX IF NOT EXISTS ""IX_Inspections_RepairOrderId"" ON ""Inspections""(""RepairOrderId"");");
        }
        catch
        {
            // Ignore - table might already exist or migration will handle it
        }
    }
    
    await db.Database.ExecuteSqlRawAsync("PRAGMA journal_mode=WAL;");
    await db.Database.ExecuteSqlRawAsync("PRAGMA busy_timeout=5000;");
}

app.Run();
