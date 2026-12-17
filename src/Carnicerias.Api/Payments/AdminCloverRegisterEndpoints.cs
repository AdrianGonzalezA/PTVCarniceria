using Carnicerias.Api.Security;
using Carnicerias.Infrastructure;
using Carnicerias.PlatformAccess;
using Microsoft.EntityFrameworkCore;

namespace Carnicerias.Api.Payments;

public static class AdminCloverRegisterEndpoints
{
    public static IEndpointRouteBuilder MapAdminCloverRegisterEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/admin/payment-gateways/clover/registers")
            .RequireOperationalPermission(PlatformPermissionCatalog.OrganizationManage);
        group.MapGet("", GetAsync);
        group.MapPut("/{terminalId:guid}", SaveAsync);
        group.MapDelete("/{terminalId:guid}", RemoveAsync);
        return endpoints;
    }
    private static async Task<IResult> GetAsync(PlatformAccessDbContext db, OperationalContextAccessor accessor,
        HttpContext http, CloverBridgeClient bridge, Carnicerias.Api.Cloud.CloudTenantRequestContext cloud, CancellationToken ct)
    {
        http.Response.Headers.CacheControl = "no-store";
        var company = accessor.Context.CompanyId;
        var gateway = await db.CloverGatewaySettings.AsNoTracking().SingleOrDefaultAsync(x => x.CompanyId == company, ct);
        var registers = await (from terminal in db.PosTerminals.AsNoTracking()
            join branch in db.Branches.AsNoTracking() on terminal.BranchId equals branch.Id
            join mapping in db.CloverRegisterSettings.AsNoTracking() on terminal.Id equals mapping.PosTerminalId into mappings
            from mapping in mappings.DefaultIfEmpty()
            where terminal.CompanyId == company && branch.CompanyId == company && !terminal.IsHistorical
            orderby branch.Name, terminal.Name
            select new { terminal.Id, terminal.Name, terminal.BranchId, BranchName = branch.Name, terminal.IsActive,
                DeviceId = mapping == null ? null : mapping.DeviceId,
                RemoteApplicationId = mapping == null ? null : mapping.RemoteApplicationId,
                IdentityMatches = mapping != null && gateway != null && mapping.CompanyId == company &&
                    mapping.ClientId == gateway.ClientId && mapping.MerchantId == gateway.MerchantId }).ToArrayAsync(ct);
        return Results.Ok(new { registers, paymentsEnabled = bridge.Enabled && cloud.IsBound && cloud.Tenant.IntegrationsEnabled });
    }
    private static async Task<IResult> SaveAsync(Guid terminalId, BindingRequest? request,
        PlatformAccessDbContext db, OperationalContextAccessor accessor, CloverAccessTokenResolver resolver,
        CloverDeviceInventoryClient inventoryClient, TimeProvider clock, HttpContext http, CloverBridgeClient bridge, Carnicerias.Api.Cloud.CloudTenantRequestContext cloud, CancellationToken ct)
    {
        if (!AllowedOrigin(http)) return Error(403, "CSRF_REJECTED");
        var company = accessor.Context.CompanyId;
        var gateway = await db.CloverGatewaySettings.AsNoTracking().SingleOrDefaultAsync(x => x.CompanyId == company, ct);
        if (request is null || !CloverRegisterSettings.ValidBinding(gateway?.ClientId, gateway?.MerchantId,
                request.RemoteApplicationId, request.DeviceId)) return Error(400, "VALIDATION_ERROR");
        var terminal = await db.PosTerminals.AsNoTracking().SingleOrDefaultAsync(x =>
            x.CompanyId == company && x.Id == terminalId && x.IsActive && !x.IsHistorical, ct);
        if (terminal is null) return Error(404, "REGISTER_NOT_FOUND");
        var access = await resolver.ResolveAsync(company, accessor.Context.UserId, ct);
        if (access.ErrorCode is { } accessError) return Error(409, accessError);
        CloverDeviceInventoryResult inventory;
        try { inventory = await inventoryClient.ListAsync(access.MerchantId!, access.Token!, ct); }
        catch (HttpRequestException) { return Error(502, "CLOVER_UNAVAILABLE"); }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested) { return Error(502, "CLOVER_UNAVAILABLE"); }
        if (inventory.ErrorCode is { } inventoryError) return Error(409, inventoryError);
        if (!inventory.Devices.Any(x => x.Id == request.DeviceId)) return Error(400, "DEVICE_NOT_IN_MERCHANT");
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var current = (await db.CloverGatewaySettings.FromSqlInterpolated(
            $"SELECT * FROM payments_cash.clover_gateway_settings WHERE \"CompanyId\" = {company} AND \"UpdatedAtUtc\" = {access.UpdatedAtUtc} FOR UPDATE").AsNoTracking().ToListAsync(ct)).SingleOrDefault();
        if (current is null || current.ClientId != gateway!.ClientId || current.MerchantId != gateway.MerchantId) return Error(409, "CLOVER_CONFIGURATION_CHANGED");
        if(await db.CloverPaymentIntents.AnyAsync(x=>x.CompanyId==company&&x.PosTerminalId==terminalId&&x.ConfirmedSaleId==null&&x.Status!=CloverPaymentStatus.Rejected,ct))return Error(409,"CLOVER_PAYMENT_ACTIVE");
        var mapping = await db.CloverRegisterSettings.SingleOrDefaultAsync(x => x.CompanyId == company && x.PosTerminalId == terminalId, ct);
        if (mapping is null)
            db.CloverRegisterSettings.Add(new(company, terminal.BranchId, terminalId, current.ClientId, current.MerchantId,
                request.RemoteApplicationId, request.DeviceId, accessor.Context.UserId, clock.GetUtcNow()));
        else mapping.Update(current.ClientId, current.MerchantId, request.RemoteApplicationId, request.DeviceId,
            accessor.Context.UserId, clock.GetUtcNow());
        try { await db.SaveChangesAsync(ct); await transaction.CommitAsync(ct); }
        catch (DbUpdateConcurrencyException) { return Error(409, "CONFIGURATION_CHANGED"); }
        catch (DbUpdateException) { return Error(409, "DEVICE_ALREADY_ASSIGNED"); }
        return Results.Ok(new { request.DeviceId, request.RemoteApplicationId, paymentsEnabled = bridge.Enabled && cloud.IsBound && cloud.Tenant.IntegrationsEnabled });
    }
    private static async Task<IResult> RemoveAsync(Guid terminalId, PlatformAccessDbContext db,
        OperationalContextAccessor accessor, HttpContext http, CancellationToken ct)
    {
        if (!AllowedOrigin(http)) return Error(403, "CSRF_REJECTED");
        await using var tx=await db.Database.BeginTransactionAsync(ct);
        await db.CloverGatewaySettings.FromSqlInterpolated($"SELECT * FROM payments_cash.clover_gateway_settings WHERE \"CompanyId\"={accessor.Context.CompanyId} FOR UPDATE").ToListAsync(ct);
        if(await db.CloverPaymentIntents.AnyAsync(x=>x.CompanyId==accessor.Context.CompanyId&&x.PosTerminalId==terminalId&&x.ConfirmedSaleId==null&&x.Status!=CloverPaymentStatus.Rejected,ct))return Error(409,"CLOVER_PAYMENT_ACTIVE");
        await db.CloverRegisterSettings.Where(x => x.CompanyId == accessor.Context.CompanyId && x.PosTerminalId == terminalId).ExecuteDeleteAsync(ct);
        await tx.CommitAsync(ct);
        return Results.NoContent();
    }
    private static bool AllowedOrigin(HttpContext context) => string.IsNullOrEmpty(context.Request.Headers.Origin) ||
        RequestOriginValidator.IsAllowed(context.Request.Headers.Origin.ToString(), context.Request);
    private static IResult Error(int status, string code) => Results.Json(new { error = new { code,
        message = "No se pudo asignar el dispositivo Clover" } }, statusCode: status);
    public sealed record BindingRequest(string RemoteApplicationId, string DeviceId);
}
