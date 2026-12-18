using System.Threading.RateLimiting;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using TimeCapsule.Data;
using TimeCapsule.Models.Entities;
using TimeCapsule.Services.Dashboard;
using TimeCapsule.Services.Goals;
using TimeCapsule.Services.Identity;
using TimeCapsule.Services.Journal;
using TimeCapsule.Services.Milestones;
using TimeCapsule.Services.SharedJourneys;
using TimeCapsule.Services.TimeCapsules;
using TimeCapsule.Services.Media;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "Connection string 'DefaultConnection' is not configured. Use dotnet user-secrets in Development or environment variables/secret manager in Production.");
}

// Registra el acceso PostgreSQL y los servicios de aplicación que coordinan las funciones del dominio.
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(connectionString));

builder.Services.Configure<AccountRecoveryOptions>(builder.Configuration.GetSection(AccountRecoveryOptions.SectionName));
builder.Services.AddScoped<IAccountRecoveryService, AccountRecoveryService>();
builder.Services.AddScoped<IAccountRecoveryPhoneProofService, AccountRecoveryPhoneProofService>();
builder.Services.AddScoped<RecoveryCodeService>();
builder.Services.AddScoped<GoalAuthorizationService>();
builder.Services.AddScoped<IGoalService, GoalService>();
builder.Services.AddScoped<IGoalInvitationService, GoalInvitationService>();
builder.Services.AddScoped<IImageService, ImageService>();
builder.Services.AddScoped<IMemoryBookService, MemoryBookService>();
builder.Services.AddScoped<IDashboardService, DashboardService>();
builder.Services.AddScoped<IJournalService, JournalService>();
builder.Services.AddScoped<IMilestoneService, MilestoneService>();
builder.Services.AddScoped<ISharedJourneyService, SharedJourneyService>();
builder.Services.AddScoped<ITimeCapsuleService, TimeCapsuleService>();

// Configura Identity, políticas de credenciales, bloqueo y emisión de tokens de seguridad.
builder.Services.AddIdentity<ApplicationUser, IdentityRole<Guid>>(options =>
{
    options.User.RequireUniqueEmail = true;

    options.Password.RequiredLength = 8;
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = true;
    options.Password.RequiredUniqueChars = 4;

    options.Lockout.AllowedForNewUsers = true;
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);

    options.SignIn.RequireConfirmedAccount = false;
    options.SignIn.RequireConfirmedEmail = false;
})
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

// Protege datos de Identity y limita la vigencia de los tokens generados por sus proveedores.
builder.Services.AddDataProtection()
    .SetApplicationName("TimeCapsule");

builder.Services.Configure<DataProtectionTokenProviderOptions>(options =>
{
    options.TokenLifespan = TimeSpan.FromHours(2);
});

builder.Services.Configure<SecurityStampValidatorOptions>(options =>
{
    options.ValidationInterval = TimeSpan.Zero;
});

// Ajusta la política de cookies para desarrollo local y exige HTTPS fuera de ese entorno.
var cookieSecurePolicy = builder.Environment.IsDevelopment()
    ? CookieSecurePolicy.SameAsRequest
    : CookieSecurePolicy.Always;

builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = "TimeCapsule.Auth";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = cookieSecurePolicy;
    options.Cookie.IsEssential = true;

    options.ExpireTimeSpan = TimeSpan.FromDays(7);
    options.SlidingExpiration = true;

    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.ReturnUrlParameter = "returnUrl";
});

// Mantiene las cookies antifalsificación aisladas y habilita su validación por encabezado.
builder.Services.AddAntiforgery(options =>
{
    options.Cookie.Name = "TimeCapsule.Antiforgery";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = cookieSecurePolicy;
    options.HeaderName = "RequestVerificationToken";
});

var authPermitLimit = Math.Max(1, builder.Configuration.GetValue<int?>("RateLimiting:AuthPermitLimit") ?? 10);
var authWindowSeconds = Math.Max(10, builder.Configuration.GetValue<int?>("RateLimiting:AuthWindowSeconds") ?? 60);

// Limita las solicitudes de autenticación por dirección IP mediante una ventana fija.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("auth", httpContext =>
    {
        var remoteIp = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        return RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: remoteIp,
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = authPermitLimit,
                Window = TimeSpan.FromSeconds(authWindowSeconds),
                QueueLimit = 0,
                AutoReplenishment = true
            });
    });
});

// Registra MVC y aplica validación antifalsificación global a las solicitudes de formularios.
builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
});

builder.Services.AddAuthorization();

var app = builder.Build();

// Configura manejo de errores y transporte HTTPS en entornos distintos de desarrollo.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // HSTS conserva el valor predeterminado de 30 días configurado por ASP.NET Core.
    app.UseHsts();
    app.UseHttpsRedirection();
}

// Añade encabezados defensivos y genera un nonce por solicitud para la política CSP.
app.Use(async (context, next) =>
{
    var nonceBytes = RandomNumberGenerator.GetBytes(32);
    var nonce = Convert.ToBase64String(nonceBytes);
    context.Items["CspNonce"] = nonce;
    context.Response.Headers.TryAdd("X-Content-Type-Options", "nosniff");
    context.Response.Headers.TryAdd("X-Frame-Options", "DENY");
    context.Response.Headers.TryAdd("Referrer-Policy", "strict-origin-when-cross-origin");
    context.Response.Headers.TryAdd(
        "Content-Security-Policy",
        $"default-src 'self'; style-src 'self' https://fonts.googleapis.com; style-src-attr 'unsafe-inline'; font-src 'self' https://fonts.gstatic.com; script-src 'self' 'nonce-{nonce}'; img-src 'self' data:; object-src 'none'; form-action 'self'; frame-ancestors 'none'; base-uri 'self'");
    await next();
});

app.UseRouting();

app.UseRateLimiter();

app.UseAuthentication();
app.UseMiddleware<TemporaryPasswordChangeMiddleware>();
app.UseAuthorization();

app.MapStaticAssets()
    .AllowAnonymous();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();

/// <summary>
/// Punto de entrada parcial expuesto para que las pruebas puedan alojar la aplicación.
/// </summary>
public partial class Program
{
}
