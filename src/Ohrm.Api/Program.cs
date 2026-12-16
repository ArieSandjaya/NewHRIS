using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Ohrm.Api.Infrastructure;
using Ohrm.Api.Security;
using Ohrm.Core.Admin;
using Ohrm.Core.Api;
using Ohrm.Core.Authentication;
using Ohrm.Core.Authorization;
using Ohrm.Core.Leave;
using Ohrm.Core.Pim;
using Ohrm.Core.Workflow;
using Ohrm.Core.Organization;
using Ohrm.Core.Setup;
using Ohrm.Domain;

var builder = WebApplication.CreateBuilder(args);

// ---- database -------------------------------------------------------------------------------------------------
var connection = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("ConnectionStrings:Default is required");
var serverVersion = Version.Parse(builder.Configuration["Database:ServerVersion"] ?? "8.4.0");
builder.Services.AddDbContext<OhrmDbContext>(options => options.UseMySql(connection, new MySqlServerVersion(serverVersion)));

// ---- core services ----------------------------------------------------------------------------------------------
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<PasswordHasher>();
builder.Services.AddSingleton<PasswordPolicy>();
builder.Services.AddScoped<IPermissionStore, EfPermissionStore>();
builder.Services.AddScoped<IRoleFacts, EfRoleFacts>();
builder.Services.AddScoped<PermissionService>();
builder.Services.AddScoped<RoleResolver>();
builder.Services.AddScoped<CurrentUser>();
builder.Services.AddScoped<LoginService>();
builder.Services.AddScoped<SetupService>();
builder.Services.AddScoped<SubunitService>();
builder.Services.AddScoped<JobTitleService>();
builder.Services.AddScoped<EmploymentStatusService>();
builder.Services.AddScoped<JobCategoryService>();
builder.Services.AddScoped<NationalityService>();
builder.Services.AddScoped<EducationService>();
builder.Services.AddScoped<LicenseService>();
builder.Services.AddScoped<LanguageService>();
builder.Services.AddScoped<MembershipService>();
builder.Services.AddScoped<SkillService>();
builder.Services.AddScoped<LocationService>();
builder.Services.AddScoped<PayGradeService>();
builder.Services.AddScoped<WorkShiftService>();
builder.Services.AddScoped<OrganizationService>();
builder.Services.AddScoped<EmployeeAccessService>();
builder.Services.AddScoped<WorkflowStateMachineService>();
builder.Services.AddScoped<UserWorkflowService>();
builder.Services.AddScoped<MenuService>();
builder.Services.AddScoped<LeaveConfigurationService>();
builder.Services.AddScoped<LeaveTypeService>();
builder.Services.AddScoped<HolidayService>();
builder.Services.AddScoped<WorkWeekService>();
builder.Services.AddScoped<ILeavePeriodChangeHandler, FifoLeavePeriodChangeHandler>();
builder.Services.AddScoped<WorkScheduleService>();
builder.Services.AddScoped<LeaveRequestQueries>();
builder.Services.AddScoped<LeaveConsumptionService>();
builder.Services.AddScoped<LeaveAllocationService>();
builder.Services.AddScoped<LeaveRequestService>();
builder.Services.AddScoped<LeaveRequestEndpointService>();
builder.Services.AddScoped<LeaveItemService>();
builder.Services.AddScoped<LeaveBalanceEndpointService>();
builder.Services.AddScoped<LeaveReportService>();
builder.Services.AddScoped<LeaveEntitlementService>();
builder.Services.AddScoped<LeaveEntitlementEndpointService>();
builder.Services.AddScoped<LeavePeriodService>();
builder.Services.AddScoped<EmployeeService>();
builder.Services.AddScoped<TerminationService>();
builder.Services.AddScoped<ReportToService>();
builder.Services.AddScoped<ReportingMethodService>();
builder.Services.AddScoped<TerminationReasonService>();
builder.Services.AddScoped<UserService>();

// ---- MVC: every endpoint passes through the API authorization gate; model errors use the standard 422 body ----------
builder.Services
    .AddControllers(options => options.Filters.Add<ApiAuthorizationFilter>())
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = context =>
        {
            var errors = context.ModelState
                .Where(kv => kv.Value != null && kv.Value.Errors.Count > 0)
                .ToDictionary(kv => kv.Key, kv => kv.Value!.Errors.Select(e => e.ErrorMessage).ToArray());
            return new ObjectResult(new ApiErrorEnvelope(422, "Invalid Parameter", new { errors })) { StatusCode = 422 };
        };
    });

// ---- session: HttpOnly cookie, sliding idle timeout (OrangeHRM default 1800 s), re-validated on every request ------
var idle = TimeSpan.FromMinutes(builder.Configuration.GetValue("Session:IdleMinutes", 30));
var secureCookie = builder.Configuration.GetValue("Session:SecureCookie", true);
builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "ohrm.sid";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = secureCookie ? CookieSecurePolicy.Always : CookieSecurePolicy.SameAsRequest;
        options.ExpireTimeSpan = idle;
        options.SlidingExpiration = true;
        options.Events.OnRedirectToLogin = context =>
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        };
        options.Events.OnRedirectToAccessDenied = context =>
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        };
        options.Events.OnValidatePrincipal = async context =>
        {
            var user = SessionClaims.FromPrincipal(context.Principal);
            var login = context.HttpContext.RequestServices.GetRequiredService<LoginService>();
            if (user == null || !await login.IsSessionStillValidAsync(user, context.HttpContext.RequestAborted))
            {
                context.RejectPrincipal();
                await context.HttpContext.SignOutAsync();
            }
        };
    });

// ---- brute-force protection on login (per client address) -----------------------------------------------------------
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("login", httpContext => RateLimitPartition.GetFixedWindowLimiter(
        httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
});

// ---- CORS for the SPA (credentials allowed only for the configured origins) -----------------------------------------
var origins = builder.Configuration.GetSection("Security:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();
builder.Services.AddCors(options => options.AddPolicy("spa", policy =>
    policy.WithOrigins(origins).AllowCredentials().AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

// ---- one-off command: `dotnet run --project src/Ohrm.Api -- setup --org "Acme" --country ID --first Ada --last Admin --user admin` ----
if (args.Length > 0 && args[0] == "setup")
{
    return await RunSetupAsync(app, args);
}

app.UseMiddleware<ApiExceptionMiddleware>();
app.UseCors("spa");
app.UseRateLimiter();
app.UseMiddleware<OriginCheckMiddleware>();
app.UseAuthentication();
app.MapControllers();
app.Run();
return 0;

static async Task<int> RunSetupAsync(WebApplication app, string[] args)
{
    var options = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    for (var i = 1; i + 1 < args.Length; i += 2)
    {
        if (args[i].StartsWith("--", StringComparison.Ordinal))
        {
            options[args[i].Substring(2)] = args[i + 1];
        }
    }

    string? Get(string key) => options.TryGetValue(key, out var v) ? v : null;

    // The password is never taken from the command line (it would end up in shell history and process listings).
    var password = Environment.GetEnvironmentVariable("OHRM_ADMIN_PASSWORD");
    if (string.IsNullOrEmpty(password))
    {
        Console.Error.Write("Admin password: ");
        password = Console.ReadLine();
    }

    var request = new SetupRequest(
        OrganizationName: Get("org") ?? string.Empty,
        CountryCode: (Get("country") ?? string.Empty).ToUpperInvariant(),
        AdminFirstName: Get("first") ?? string.Empty,
        AdminLastName: Get("last") ?? string.Empty,
        AdminUserName: Get("user") ?? string.Empty,
        AdminPassword: password ?? string.Empty,
        AdminEmail: Get("email"),
        AdminContact: Get("contact"),
        LanguageCode: Get("language") ?? "en_US");

    using var scope = app.Services.CreateScope();
    var setup = scope.ServiceProvider.GetRequiredService<SetupService>();
    try
    {
        await setup.InstallAsync(request);
        Console.WriteLine("Installed. You can now sign in as '" + request.AdminUserName + "'.");
        return 0;
    }
    catch (InvalidParamApiException ex)
    {
        foreach (var error in ex.Errors)
        {
            Console.Error.WriteLine(error.Key + ": " + string.Join("; ", error.Value));
        }
        return 2;
    }
    catch (ApiException ex)
    {
        Console.Error.WriteLine(ex.Message);
        return 2;
    }
}

/// <summary>Makes the entry point visible to integration tests.</summary>
public partial class Program
{
}
