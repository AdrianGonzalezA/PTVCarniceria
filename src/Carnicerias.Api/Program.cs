using Carnicerias.Api.Cloud;
using Carnicerias.Infrastructure;
using Carnicerias.PlatformAccess;
using Carnicerias.Api.Sessions;
using Carnicerias.Api.Security;
using Carnicerias.Api.Users;
using Carnicerias.Api.Catalog;
using Carnicerias.Api.Sales;
using Carnicerias.Api.Inventory;
using Carnicerias.Api.Production;
using Carnicerias.Api.Pos;
using Carnicerias.Api.Organization;
using Carnicerias.Api.History;
using Carnicerias.Api.Fiscal;
using Carnicerias.Api.Customers;
using Carnicerias.Api.ExcelImport;
using Carnicerias.Api.Payments;
using Carnicerias.Api.Federation;
using Carnicerias.Api.Contracts;
using Carnicerias.Domain.PlatformAccess;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);
if (builder.Configuration.GetValue<bool>("CloudTenant:Enabled"))
    builder.Configuration.AddKeyPerFile("/run/secrets/aspnet", optional: false);
var cloudTenant = CloudTenantSettings.FromConfiguration(builder.Configuration);
var tenantRouting = CloudTenantRouterOptions.FromConfiguration(builder.Configuration, cloudTenant);
var saasOperator = SaasOperatorSettings.FromConfiguration(builder.Configuration);
if (saasOperator is not null)
{
    builder.Services.AddSingleton(saasOperator);
    builder.Services.AddSingleton(new SaasControlStore(saasOperator.ConnectionString));
    builder.Services.AddScoped<SaasOperatorAuthorization>();
    builder.Services.AddScoped<SaasTenantInspector>();
}
builder.Services.AddScoped<CloudTenantRequestContext>();
if (tenantRouting is not null)
{
    builder.Host.UseDefaultServiceProvider(options => { options.ValidateScopes = true; options.ValidateOnBuild = true; });
    builder.Services.AddSingleton(cloudTenant!);
    builder.Services.AddSingleton(tenantRouting);
    builder.Services.AddSingleton<CloudTenantRouter>();
    builder.Services.AddSingleton<ICloudTenantResolver>(services => services.GetRequiredService<CloudTenantRouter>());
    builder.Services.AddSingleton<CloudTenantProtectionProviders>();
    builder.Services.AddHttpContextAccessor();
    builder.Services.AddTransient<CloudTenantIntegrationHandler>();
    builder.Services.ConfigureHttpClientDefaults(client => client.AddHttpMessageHandler<CloudTenantIntegrationHandler>());
}
if (tenantRouting is null && cloudTenant is { IntegrationsEnabled: false })
{
    builder.Services.AddTransient<CloudDisabledIntegrationHandler>();
    builder.Services.ConfigureHttpClientDefaults(client => client.AddHttpMessageHandler<CloudDisabledIntegrationHandler>());
}
builder.Configuration.AddJsonFile("appsettings.Notifications.Local.json", optional: true, reloadOnChange: true);
if (builder.Configuration.GetValue<bool>("Clover:TunnelOnly"))
{
    // The tunnel is a separate process; Windows EventLog is not writable by the dev account.
    builder.Logging.ClearProviders();
    builder.Logging.AddConsole();
}
builder.Services.AddDbContext<PlatformAccessDbContext>((services, options) =>
{
    var configuration = services.GetRequiredService<IConfiguration>();
    var connectionString = (tenantRouting is not null
        ? services.GetRequiredService<CloudTenantRequestContext>().Tenant.ConnectionString
        : cloudTenant?.ConnectionString) ?? configuration.GetConnectionString("PlatformAccess")
        ?? Environment.GetEnvironmentVariable("CARNICERIAS_CONNECTION_STRING")
        ?? throw new InvalidOperationException("Configure the application database explicitly before accessing it.");
    options.UseNpgsql(connectionString);
});
builder.Services.AddScoped<TenantDirectoryStore>();
builder.Services.AddScoped<CloudTenantDirectoryAccess>();
builder.Services.AddSingleton<IPasswordHasher, Argon2idPasswordHasher>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton(services => BranchServiceSettings.FromConfiguration(
    services.GetRequiredService<IConfiguration>()));
var dataProtection = builder.Services.AddDataProtection().SetApplicationName("Carnicerias.Fiscal");
if (cloudTenant is not null)
    dataProtection.SetApplicationName("Carnicerias.Cloud." + cloudTenant.TenantId)
        .PersistKeysToFileSystem(new DirectoryInfo(cloudTenant.DataProtectionKeysPath));
if (tenantRouting is not null)
    builder.Services.AddScoped<IDataProtectionProvider>(services => services.GetRequiredService<CloudTenantProtectionProviders>()
        .Get(services.GetRequiredService<CloudTenantRequestContext>().Tenant));
builder.Services.AddHttpClient<ArcaWsaaClient>(client => client.Timeout = TimeSpan.FromSeconds(45));
builder.Services.AddHttpClient<ArcaWsfeClient>(client => client.Timeout = TimeSpan.FromSeconds(45));
builder.Services.AddHttpClient<ArcaRegistryClient>(client => client.Timeout = TimeSpan.FromSeconds(15));
builder.Services.AddHttpClient<MercadoPagoPointClient>(client => client.Timeout = TimeSpan.FromSeconds(30));
builder.Services.AddHttpClient<MercadoPagoQrClient>(client => client.Timeout = TimeSpan.FromSeconds(30));
builder.Services.AddHttpClient<MercadoPagoStaticQrClient>(client => client.Timeout = TimeSpan.FromSeconds(30))
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
builder.Services.AddHttpClient<MercadoPagoOrderLookupClient>(client => client.Timeout = TimeSpan.FromSeconds(30));
builder.Services.AddHttpClient<CloverOAuthClient>(client => client.Timeout = TimeSpan.FromSeconds(20))
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
builder.Services.AddHttpClient<CloverMerchantProbeClient>(client => client.Timeout = TimeSpan.FromSeconds(15))
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
builder.Services.AddHttpClient<CloverBridgeClient>(client => client.Timeout = TimeSpan.FromSeconds(75))
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
builder.Services.AddHttpClient<CloverDeviceInventoryClient>(client => client.Timeout = TimeSpan.FromSeconds(15))
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
builder.Services.AddSingleton<ArcaSimulationState>();
if (tenantRouting is null)
{
    builder.Services.AddSingleton(services => new ArcaWsaaTicketCache(
        services.GetRequiredService<IDataProtectionProvider>(), services.GetRequiredService<IConfiguration>(),
        services.GetRequiredService<ILogger<ArcaWsaaTicketCache>>()));
    builder.Services.AddSingleton<ArcaHomologationTicketProvider>();
    builder.Services.AddSingleton<ArcaProductionRegistryTicketProvider>();
}
else
{
    // Persistent encrypted cache and its file lock coordinate requests; no request captures another tenant.
    builder.Services.AddScoped<ArcaWsaaTicketCache>();
    builder.Services.AddScoped<ArcaHomologationTicketProvider>();
    builder.Services.AddScoped<ArcaProductionRegistryTicketProvider>();
}
builder.Services.AddScoped<ArcaSettingsResolver>();
builder.Services.AddScoped<ArcaRegistrySettingsResolver>();
builder.Services.AddScoped<ArcaRegistryAccess>();
builder.Services.AddScoped<SaleReturnCreditNoteIssuer>();
builder.Services.AddHttpClient<MercadoPagoSaleRefundClient>(client => client.Timeout = TimeSpan.FromSeconds(25));
builder.Services.AddScoped<MercadoPagoSettingsResolver>();
builder.Services.AddScoped<CloverSettingsProtector>();
builder.Services.AddScoped<CloverAccessTokenResolver>();
builder.Services.AddScoped(services => new SessionAuthenticationService(
    services.GetRequiredService<PlatformAccessDbContext>(), services.GetRequiredService<IPasswordHasher>(),
    services.GetRequiredService<TimeProvider>(), tenantRouting is null ? null : services.GetRequiredService<CloudTenantRequestContext>().Tenant.CompanyId));
builder.Services.AddScoped(services => new PosTerminalAuthenticationService(
    services.GetRequiredService<PlatformAccessDbContext>(), tenantRouting is null ? null : services.GetRequiredService<CloudTenantRequestContext>().Tenant.CompanyId));
builder.Services.AddScoped<PosTerminalProvisioningService>();
builder.Services.AddScoped<OperationalContextAccessService>();
builder.Services.AddScoped<OperationalContextAccessor>();
builder.Services.AddScoped<OperationalContextChangeGuard>();
builder.Services.AddScoped<IOperationalContextChangeBlocker, CashierShiftContextChangeBlocker>();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    if (saasOperator is not null)
        options.AddPolicy("saas-operator-login", context => RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "local", _ => new FixedWindowRateLimiterOptions
            { PermitLimit = 10, Window = TimeSpan.FromMinutes(5), QueueLimit = 0, AutoReplenishment = true }));
    options.OnRejected = async (rejection, cancellationToken) =>
    {
        if (!rejection.HttpContext.Request.Path.StartsWithSegments("/api/central/v1")) return;
        rejection.HttpContext.Response.Headers.CacheControl = "no-store";
        await rejection.HttpContext.Response.WriteAsJsonAsync(
            new ErrorResponse(new ApiError("RATE_LIMITED", "No se pudo completar la solicitud", [])),
            cancellationToken);
    };
    options.AddPolicy("terminal-activation", context => RateLimitPartition.GetFixedWindowLimiter(context.Connection.RemoteIpAddress?.ToString() ?? "local", _ => new FixedWindowRateLimiterOptions { PermitLimit=20, Window=TimeSpan.FromMinutes(5), QueueLimit=0, AutoReplenishment=true }));
    options.AddPolicy("offline-upload", context => RateLimitPartition.GetFixedWindowLimiter(context.Connection.RemoteIpAddress?.ToString() ?? "local", _ => new FixedWindowRateLimiterOptions { PermitLimit=240, Window=TimeSpan.FromMinutes(1), QueueLimit=0, AutoReplenishment=true }));
    options.AddFixedWindowLimiter("clover-public", limiter =>
    {
        limiter.PermitLimit = 30;
        limiter.Window = TimeSpan.FromMinutes(1);
        limiter.QueueLimit = 0;
        limiter.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
    });
    options.AddFixedWindowLimiter("branch-service", limiter =>
    {
        limiter.PermitLimit = 30;
        limiter.Window = TimeSpan.FromMinutes(1);
        limiter.QueueLimit = 0;
        limiter.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
    });
    options.AddFixedWindowLimiter("branch-central-credential", limiter =>
    {
        limiter.PermitLimit = 10;
        limiter.Window = TimeSpan.FromMinutes(1);
        limiter.QueueLimit = 0;
        limiter.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
    });
    options.AddPolicy("withdrawal-pin", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "local",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
});

var app = builder.Build();
if (tenantRouting is not null)
    app.UseCloudTenantRouting(cloudTenant!);
if (cloudTenant is not null)
{
    if (tenantRouting is null)
    {
    await using var scope = app.Services.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<PlatformAccessDbContext>();
    if (!await CloudTenantValidation.MatchesAsync(db, cloudTenant) ||
        !await CloudTenantValidation.CanReadIntegrationsAsync(db, cloudTenant, scope.ServiceProvider.GetRequiredService<IDataProtectionProvider>()) ||
        cloudTenant.DirectoryEnabled && await scope.ServiceProvider.GetRequiredService<CloudTenantDirectoryAccess>().FindReadyAsync(cloudTenant) is null)
        throw new InvalidOperationException("Cloud tenant does not match the provisioned database.");
    }
    app.Use(async (context, next) =>
    {
        if (!context.Request.Path.StartsWithSegments("/api") && !context.Request.Path.StartsWithSegments("/clover") ||
            context.Request.Path.StartsWithSegments("/api/health"))
        { await next(context); return; }
        var selected = tenantRouting is null ? cloudTenant : context.RequestServices.GetRequiredService<CloudTenantRequestContext>().Tenant;
        if (!CloudTenantBoundary.AllowsRequest(context.Request.Method, context.Request.Path.Value ?? "", selected.IntegrationsEnabled))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await context.Response.WriteAsJsonAsync(new { error = new { code = "CLOUD_LAB_SERVICE_DISABLED", message = "Servicio deshabilitado en el laboratorio cloud." } });
            return;
        }
        await next(context);
    });
}
app.UseCloudTenantDirectory(cloudTenant, tenantRouting is not null);
var branchServiceSettings = app.Services.GetRequiredService<BranchServiceSettings>();
if (branchServiceSettings.IsRequested && !branchServiceSettings.IsEnabled)
    BranchServiceEndpoints.LogConfigurationIncomplete(app.Logger);
var serveWeb = !app.Configuration.GetValue<bool>("Clover:TunnelOnly") &&
    app.Environment.WebRootPath is { } webRoot &&
    File.Exists(Path.Combine(webRoot, "index.html"));

if (serveWeb)
{
    if (tenantRouting is not null) app.UseCloudCompanyMicrosites();
    app.UseDefaultFiles();
    app.UseStaticFiles();
}

app.UseRouting();
app.UseRateLimiter();

if (app.Configuration.GetValue<bool>("Clover:TunnelOnly"))
{
    app.Use(async (context, next) =>
    {
        if (!CloverTunnelBoundary.Allows(context.Request.Method, context.Request.Path.Value))
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }

        context.Response.Headers.CacheControl = "no-store";
        await next(context);
    });

    app.MapPublicCloverOAuthEndpoints();
}
else if (tenantRouting is not null)
{
    // The routing middleware requires an explicit tenant and configured public origin.
    app.MapPublicCloverOAuthEndpoints();
}

app.MapGet("/api/health", () => Results.Ok(new { status = "healthy" }));
if (!app.Configuration.GetValue<bool>("Clover:TunnelOnly"))
    app.MapBranchServiceEndpoints(branchServiceSettings);
if (!app.Configuration.GetValue<bool>("Clover:TunnelOnly"))
    app.MapAdminBranchCentralConnectionEndpoints(branchServiceSettings);
if (cloudTenant is not null)
    app.MapGet("/api/health/ready", async (HttpContext context, CancellationToken ct) =>
    {
        try
        {
            if (tenantRouting is not null && !context.Request.PathBase.HasValue)
                return await context.RequestServices.GetRequiredService<CloudTenantRouter>().ControlIsReadyAsync(ct)
                    ? Results.Ok(new { status = "ready", tenant = cloudTenant.Code })
                    : Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
            var selected = tenantRouting is null ? cloudTenant : context.RequestServices.GetRequiredService<CloudTenantRequestContext>().Tenant;
            var db = context.RequestServices.GetRequiredService<PlatformAccessDbContext>();
            var protection = context.RequestServices.GetRequiredService<IDataProtectionProvider>();
            var directory = context.RequestServices.GetRequiredService<CloudTenantDirectoryAccess>();
            return (tenantRouting is null || await TerminalActivationSchema.ReadyAsync(db,ct)) && await CloudTenantValidation.MatchesAsync(db, selected, ct) &&
                await CloudTenantValidation.CanReadIntegrationsAsync(db, selected, protection, ct) &&
                (!selected.DirectoryEnabled || await directory.FindReadyAsync(selected, ct) is not null)
                ? Results.Ok(new { status = "ready", tenant = selected.Code })
                : Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }
    });
app.MapCloudTenantDirectoryEndpoints(cloudTenant, tenantRouting is not null);
if (saasOperator is not null)
{
    app.MapSaasOperatorEndpoints();
    app.MapFallback("/superadmin/api/{**path}", () => Results.NotFound());
}
if (tenantRouting is not null) { app.MapSaasCompanySetupEndpoints(); app.MapTerminalActivationEndpoints(); }
app.MapSessionEndpoints();
app.MapManufacturerEndpoints();
app.MapUserEndpoints();
app.MapCompanyRolePermissionEndpoints();
app.MapCatalogEndpoints();
app.MapPaymentDetailCatalogEndpoints();
app.MapAdminCategoryEndpoints();
app.MapAdminProductEndpoints();
app.MapAdminProductTaxEndpoints();
app.MapAdminTaxCatalogEndpoints();
app.MapAdminTaxAssignmentEndpoints();
app.MapAdminProductCodeEndpoints();
app.MapAdminPriceListEndpoints();
app.MapAdminProductPriceEndpoints();
app.MapAdminOrganizationEndpoints();
app.MapCompanyProfileEndpoints();
app.MapAdminArcaSettingsEndpoints();
app.MapAdminArcaRegistryEndpoints();
app.MapAdminMercadoPagoSettingsEndpoints();
app.MapAdminCloverOAuthEndpoints();
app.MapAdminCloverRegisterEndpoints();
app.MapCloverPaymentEndpoints();
app.MapAdminTerminalEndpoints();
app.MapAdminBranchDeviceEndpoints();
app.MapAdminHistoryEndpoints();
app.MapAdminReceiptEndpoints();
app.MapFiscalSalesBookEndpoints();
app.MapAdminCustomerEndpoints();
app.MapAdminExcelImportEndpoints();
app.MapPosCustomerEndpoints();
app.MapPosCustomerProfileEndpoints();
app.MapCustomerCollectionEndpoints();
app.MapCustomerCollectionCorrectionEndpoints();
app.MapAdminAccountEndpoints();
app.MapSaleDraftEndpoints();
app.MapScaleManualOverrideEndpoints();
app.MapSaleCheckoutEndpoints();
app.MapSaleConfirmationEndpoints();
Carnicerias.Api.Offline.OfflineSaleEndpoints.MapOfflineSaleEndpoints(app);
app.MapMercadoPagoPaymentEndpoints();
app.MapIntegratedGatewayAvailabilityEndpoints();
app.MapMercadoPagoWebhookEndpoints();
app.MapFiscalDocumentEndpoints();
app.MapSaleReturnEndpoints();
app.MapInventoryEndpoints();
app.MapInventoryReceiptEndpoints();
app.MapInventoryTransferEndpoints();
app.MapInventoryTransferReceiptEndpoints();
app.MapPhysicalStockCountEndpoints();
app.MapProductionClassifierEndpoints();
app.MapProductionOrderEndpoints();
app.MapAdminSupplierEndpoints();
app.MapBarcodePreviewEndpoints();
app.MapBarcodeProfileEndpoints();
app.MapInventoryPieceEndpoints();
app.MapCashierShiftEndpoints();
app.MapCashWithdrawalEndpoints();
app.MapPosTerminalEndpoints();

if (serveWeb)
{
    // Unknown API paths must not return the Angular shell with HTTP 200.
    app.MapFallback("/api/{**path}", () => Results.NotFound());
    app.MapFallbackToFile("index.html");
}

app.Run();

public partial class Program;
