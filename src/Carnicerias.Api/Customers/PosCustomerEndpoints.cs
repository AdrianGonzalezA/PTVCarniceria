using System.Text;
using System.Data;
using Npgsql;
using Carnicerias.Api.Contracts;
using Carnicerias.Api.Fiscal;
using Carnicerias.Api.Security;
using Carnicerias.Infrastructure;
using Carnicerias.PlatformAccess;
using Microsoft.EntityFrameworkCore;

namespace Carnicerias.Api.Customers;

public static class PosCustomerEndpoints
{
    private static readonly Action<ILogger, string, Exception?> LogFiscalLookupState =
        LoggerMessage.Define<string>(LogLevel.Warning, new EventId(1501, "FiscalLookupState"),
            "Fiscal lookup fallback: {Reason}");
    private static readonly Action<ILogger, string, string, Exception?> LogFiscalLookupFailure =
        LoggerMessage.Define<string, string>(LogLevel.Warning, new EventId(1502, "FiscalLookupFailure"),
            "Fiscal lookup fallback at {Stage}: {Reason}");

    public static IEndpointRouteBuilder MapPosCustomerEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/customers/credit-options", OptionsAsync)
            .RequireOperationalPermission(PlatformPermissionCatalog.PosAccountCharge);
        endpoints.MapGet("/api/customers/account-options", AccountOptionsAsync)
            .RequireOperationalPermission(PlatformPermissionCatalog.PosAccountCharge);
        endpoints.MapGet("/api/customers/fiscal-options", FiscalOptionsAsync)
            .RequireOperationalContext();
        endpoints.MapGet("/api/customers/fiscal-lookup", FiscalLookupAsync)
            .RequireOperationalContext();
        endpoints.MapPost("/api/customers/fiscal-lookup", FiscalLookupAsync).RequireOperationalContext();
        endpoints.MapGet("/api/customers/{customerId:guid}/account", AccountAsync)
            .RequireOperationalPermission(PlatformPermissionCatalog.PosAccountCharge);
        return endpoints;
    }

    private static async Task<IResult> AccountAsync(
        Guid customerId, PlatformAccessDbContext db, OperationalContextAccessor accessor,
        CancellationToken cancellationToken, int page = 1)
    {
        if (customerId == Guid.Empty || page is < 1 or > 10_000)
            return Results.Json(new ErrorResponse(new ApiError("VALIDATION_ERROR",
                "No se pudo completar la solicitud", [])), statusCode: StatusCodes.Status400BadRequest);

        var companyId = accessor.Context.CompanyId;
        var customer = await db.CustomerAccounts.AsNoTracking().Where(item =>
            item.CompanyId == companyId && item.Id == customerId)
            .Select(item => new { item.Id, item.Code, item.Name, item.IsActive, item.CreditEnabled })
            .SingleOrDefaultAsync(cancellationToken);
        if (customer is null) return Results.NotFound();

        var charges = db.CustomerSaleCharges.AsNoTracking().Where(charge =>
            charge.CompanyId == companyId && charge.CustomerId == customerId);
        var totalCharges = await charges.SumAsync(charge => (decimal?)charge.Amount, cancellationToken) ?? 0;
        var allocations = db.CustomerCollectionAllocations.AsNoTracking().Where(item =>
            item.CompanyId == companyId && item.CustomerId == customerId && !item.Receipt.IsVoided);
        var totalAllocated = await allocations.SumAsync(item => (decimal?)item.Amount, cancellationToken) ?? 0;
        var creditAvailable = await db.CustomerCollectionReceipts.AsNoTracking()
            .Where(item => item.CompanyId == companyId && item.CustomerId == customerId && !item.IsVoided)
            .SumAsync(item => (decimal?)item.CreditAmount, cancellationToken) ?? 0;
        creditAvailable -= await db.CustomerCreditApplications.AsNoTracking()
            .Where(item => item.CompanyId == companyId && item.CustomerId == customerId)
            .SumAsync(item => (decimal?)item.Amount, cancellationToken) ?? 0;
        var count = await charges.CountAsync(cancellationToken);
        var pageCharges = await charges.OrderBy(charge => charge.CreatedAtUtc).ThenBy(charge => charge.Id)
            .Skip((page - 1) * 50).Take(50)
            .Select(charge => new { charge.SaleId, charge.CreatedAtUtc, charge.Amount })
            .ToArrayAsync(cancellationToken);
        var saleIds = pageCharges.Select(item => item.SaleId).ToArray();
        var appliedBySale = await allocations.Where(item => saleIds.Contains(item.SaleId))
            .GroupBy(item => item.SaleId)
            .Select(group => new { SaleId = group.Key, Amount = group.Sum(item => item.Amount) })
            .ToDictionaryAsync(item => item.SaleId, item => item.Amount, cancellationToken);
        var sales = pageCharges.Select(charge => new AccountSale(charge.SaleId,
            charge.CreatedAtUtc, charge.Amount, charge.Amount - appliedBySale.GetValueOrDefault(charge.SaleId)))
            .ToArray();
        return Results.Ok(new CustomerAccountResponse(customer.Id, customer.Code, customer.Name,
            customer.IsActive, customer.CreditEnabled, totalCharges - totalAllocated,
            creditAvailable, count, page, sales));
    }

    private static async Task<IResult> OptionsAsync(
        PlatformAccessDbContext db, OperationalContextAccessor accessor,
        CancellationToken cancellationToken, string? search = null)
    {
        if ((search?.Length ?? 0) > 100)
            return Results.Json(new ErrorResponse(new ApiError("VALIDATION_ERROR",
                "No se pudo completar la solicitud", [])), statusCode: StatusCodes.Status400BadRequest);

        var query = db.CustomerAccounts.AsNoTracking().Where(customer =>
            customer.CompanyId == accessor.Context.CompanyId && customer.IsActive && customer.CreditEnabled);
        var normalized = search?.Trim().Normalize(NormalizationForm.FormKC);
        if (!string.IsNullOrEmpty(normalized))
        {
            var pattern = $"%{EscapeLike(normalized)}%";
            query = query.Where(customer => EF.Functions.ILike(customer.Code, pattern, "\\") ||
                EF.Functions.ILike(customer.Name, pattern, "\\"));
        }
        var options = await query.OrderBy(customer => customer.Name).ThenBy(customer => customer.Id)
            .Take(20).Select(customer => new CustomerOption(customer.Id, customer.Code, customer.Name))
            .ToArrayAsync(cancellationToken);
        return Results.Ok(options);
    }

    private static async Task<IResult> AccountOptionsAsync(
        PlatformAccessDbContext db, OperationalContextAccessor accessor,
        CancellationToken cancellationToken, string? search = null)
    {
        if ((search?.Length ?? 0) > 100)
            return Results.Json(new ErrorResponse(new ApiError("VALIDATION_ERROR",
                "No se pudo completar la solicitud", [])), statusCode: StatusCodes.Status400BadRequest);

        var query = db.CustomerAccounts.AsNoTracking().Where(customer =>
            customer.CompanyId == accessor.Context.CompanyId);
        var normalized = search?.Trim().Normalize(NormalizationForm.FormKC);
        if (!string.IsNullOrEmpty(normalized))
        {
            var pattern = $"%{EscapeLike(normalized)}%";
            query = query.Where(customer => EF.Functions.ILike(customer.Code, pattern, "\\") ||
                EF.Functions.ILike(customer.Name, pattern, "\\"));
        }
        var options = await query.OrderBy(customer => customer.Name).ThenBy(customer => customer.Id)
            .Take(20).Select(customer => new CustomerOption(customer.Id, customer.Code, customer.Name))
            .ToArrayAsync(cancellationToken);
        return Results.Ok(options);
    }

    private static async Task<IResult> FiscalOptionsAsync(
        PlatformAccessDbContext db, OperationalContextAccessor accessor,
        CancellationToken cancellationToken, string? search = null)
    {
        if ((search?.Length ?? 0) > 100)
            return Results.Json(new ErrorResponse(new ApiError("VALIDATION_ERROR",
                "No se pudo completar la solicitud", [])), statusCode: StatusCodes.Status400BadRequest);
        var query = db.CustomerAccounts.AsNoTracking().Where(customer =>
            customer.CompanyId == accessor.Context.CompanyId && customer.IsActive);
        var normalized=search?.Trim().Normalize(NormalizationForm.FormKC);
        if(!string.IsNullOrWhiteSpace(normalized)){
            if(normalized.All(c=>char.IsAsciiDigit(c)||c is '-' or ' '))normalized=new string(normalized.Where(char.IsAsciiDigit).ToArray());
            foreach(var term in normalized.Split(' ',StringSplitOptions.RemoveEmptyEntries).Take(8)){
                var pattern=$"%{EscapeLike(term)}%";
                query=query.Where(c=>EF.Functions.ILike(c.Code,pattern,"\\")||EF.Functions.ILike(c.Name,pattern,"\\")||
                    c.FiscalDocumentNumber!=null&&EF.Functions.ILike(c.FiscalDocumentNumber,pattern,"\\")||
                    c.Email!=null&&EF.Functions.ILike(c.Email,pattern,"\\")||c.Phone!=null&&EF.Functions.ILike(c.Phone,pattern,"\\"));
            }
        }
        var rows = await query.OrderBy(customer => customer.Name).ThenBy(customer => customer.Id)
            .Take(20).ToArrayAsync(cancellationToken);
        return Results.Ok(rows.Select(customer => new FiscalCustomerOption(customer.Id,
            customer.Code, customer.Name, customer.FiscalTaxStatus switch
            {
                SaleRecipientTaxStatus.FinalConsumer => "finalConsumer",
                SaleRecipientTaxStatus.Registered => "registered",
                SaleRecipientTaxStatus.SmallTaxpayer => "smallTaxpayer",
                SaleRecipientTaxStatus.Exempt => "exempt",
                _ => null
            }, customer.FiscalDocumentNumber, customer.FiscalAddress,
            customer.FiscalLocality, customer.FiscalProvince,customer.Email,customer.Phone,
            customer.FiscalDocumentType,customer.FiscalPostalCode,customer.ProfileUpdatedAtUtc,customer.ArcaUpdatedAtUtc)).ToArray());
    }

    private static async Task<IResult> FiscalLookupAsync(string? cuit,
        PlatformAccessDbContext db, OperationalContextAccessor accessor,
        ArcaSettingsResolver settingsResolver, ArcaHomologationTicketProvider ticketProvider,
        ArcaRegistryClient registry, ILoggerFactory loggerFactory,
        HttpContext http,TimeProvider time,CancellationToken cancellationToken)
    {
        http.Response.Headers.CacheControl="no-store";
        var origin=http.Request.Headers.Origin.ToString();
        if(HttpMethods.IsPost(http.Request.Method)&&!string.IsNullOrEmpty(origin)&&!RequestOriginValidator.IsAllowed(origin,http.Request))return Results.StatusCode(403);
        if (!FiscalCuit.IsValid(cuit))
            return Results.Json(new ErrorResponse(new ApiError("VALIDATION_ERROR",
                "Ingresá un CUIT válido de 11 dígitos", [])),
                statusCode: StatusCodes.Status400BadRequest);

        var local = await db.CustomerAccounts.AsNoTracking().Where(customer =>
                customer.CompanyId == accessor.Context.CompanyId && customer.IsActive &&
                customer.FiscalDocumentNumber == cuit)
            .OrderBy(customer => customer.Id).FirstOrDefaultAsync(cancellationToken);
        var logger = loggerFactory.CreateLogger("Carnicerias.ArcaFiscalLookup");
        var stage = "settings";
        try
        {
            var settings = await settingsResolver.ResolveAsync(accessor.Context.CompanyId,
                cancellationToken);
            if (!settings.IsConfigured)
            {
                LogFiscalLookupState(logger, "ARCA configuration incomplete", null);
                return ManualFallback(local, cuit!);
            }
            stage = "wsaa";
            var ticket = await ticketProvider.GetAsync(settings,
                ArcaWsaaClient.RegistryService, cancellationToken);
            stage = "registry";
            var lookup = await registry.LookupAsync(ticket, cuit!, cancellationToken);
            if (lookup.Person is not { } person)
            {
                LogFiscalLookupState(logger,
                    $"taxpayer unavailable in homologation registry: {lookup.Unavailability}", null);
                return ManualFallback(local, cuit!, lookup.Unavailability switch
                {
                    ArcaRegistryUnavailability.NotFound =>
                        "El CUIT no figura en el padrón de ARCA homologación. Completá y verificá la ficha manualmente.",
                    ArcaRegistryUnavailability.Inactive =>
                        "ARCA informó que el CUIT no está activo. Verificá la situación fiscal antes de emitir.",
                    ArcaRegistryUnavailability.CuitMismatch =>
                        "ARCA devolvió una ficha para otro CUIT. Verificá los datos antes de emitir.",
                    ArcaRegistryUnavailability.ConstanciaUnavailable =>
                        lookup.Detail is { } detail
                            ? $"ARCA informó: {detail.TrimEnd('.')}. Verificá la ficha manualmente."
                            : "ARCA no pudo emitir una constancia para este CUIT. Verificá la ficha manualmente.",
                    _ => "ARCA devolvió una ficha incompleta. Completá y verificá los datos manualmente."
                });
            }
            var updated=false;string? updateNotice=null;
            if(HttpMethods.IsPost(http.Request.Method)){
                try{
                    await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable,cancellationToken);
                    var matches=await db.CustomerAccounts.Where(c=>c.CompanyId==accessor.Context.CompanyId&&c.IsActive&&c.FiscalDocumentNumber==cuit).Take(2).ToArrayAsync(cancellationToken);
                    var target=matches.Length==1?matches[0]:null;
                    if(matches.Length>1)updateNotice="Hay varias fichas con este documento; seleccioná la correcta para editarla.";
                    else if(target is not null&&(local is null||target.ProfileUpdatedAtUtc!=local.ProfileUpdatedAtUtc))updateNotice="La ficha cambió durante la consulta; no se sobrescribieron esos cambios.";
                    else{
                        if(target is null&&!string.IsNullOrWhiteSpace(person.Name)&&!string.IsNullOrWhiteSpace(person.Address)&&person.TaxStatus is not null)
                            target=new CustomerAccount(accessor.Context.CompanyId,"C-"+Guid.NewGuid().ToString("N"),person.Name);
                        if(target is not null&&CustomerRegistryUpdater.Apply(target,person,time.GetUtcNow())){
                            if(matches.Length==0)db.CustomerAccounts.Add(target);
                            await db.SaveChangesAsync(cancellationToken);await tx.CommitAsync(cancellationToken);local=target;updated=true;
                        }
                    }
                }catch(DbUpdateConcurrencyException){updateNotice="La ficha cambió; recargá los datos antes de guardarla.";}
                catch(DbUpdateException e)when(e.InnerException is PostgresException {SqlState:"23505" or "40001" or "40P01"}){updateNotice="Otra sesión modificó la ficha; recargá los datos.";}
                catch(PostgresException e)when(e.SqlState is "40001" or "40P01"){updateNotice="Otra sesión modificó la ficha; recargá los datos.";}
            }
            return Results.Ok(new FiscalLookupResponse("arca",local?.Id,local?.Code,
                person.Name??local?.Name,cuit!,person.Address??local?.FiscalAddress,
                person.Locality??local?.FiscalLocality,person.Province??local?.FiscalProvince,person.TaxStatus,
                updateNotice??lookup.Detail??(updated?"Ficha actualizada con los datos de ARCA.":null),
                local?.Email,local?.Phone,person.DocumentType??local?.FiscalDocumentType,
                person.PostalCode??local?.FiscalPostalCode,local?.ProfileUpdatedAtUtc,local?.ArcaUpdatedAtUtc,updated));
        }
        catch (Exception error) when (!cancellationToken.IsCancellationRequested &&
            error is HttpRequestException or TaskCanceledException or InvalidDataException or
                InvalidOperationException or System.Xml.XmlException or
                System.Security.Cryptography.CryptographicException or ArcaWsaaFaultException or IOException)
        {
            var reason = error is ArcaWsaaFaultException fault ? $"WSAA_{fault.Code}" :
                error is HttpRequestException httpFailure ? $"HTTP_{httpFailure.HttpRequestError}" :
                error.GetType().Name;
            LogFiscalLookupFailure(logger, stage, reason, null);
            return ManualFallback(local, cuit!, error is ArcaWsaaFaultException authorization
                ? authorization.Code.EndsWith("coe.notAuthorized", StringComparison.OrdinalIgnoreCase)
                    ? "ARCA no autorizó este certificado para consultar el padrón. Avisá al administrador y completá la ficha manualmente."
                    : authorization.Code.EndsWith("coe.alreadyAuthenticated", StringComparison.OrdinalIgnoreCase)
                        ? "ARCA mantiene un ticket de acceso vigente que esta instancia no pudo recuperar. Reintentá más tarde; el padrón no fue consultado."
                        : null
                : null);
        }
    }

    private static IResult ManualFallback(CustomerAccount? local, string cuit, string? notice = null) =>
        Results.Ok(new FiscalLookupResponse("manual", local?.Id, local?.Code, local?.Name, cuit,
            local?.FiscalAddress, local?.FiscalLocality, local?.FiscalProvince,
            TaxStatus(local?.FiscalTaxStatus),
            notice ?? "No se obtuvieron datos de ARCA. Completá y verificá la ficha manualmente.",
            local?.Email,local?.Phone,local?.FiscalDocumentType,local?.FiscalPostalCode,local?.ProfileUpdatedAtUtc,local?.ArcaUpdatedAtUtc));

    private static string? TaxStatus(SaleRecipientTaxStatus? status) => status switch
    {
        SaleRecipientTaxStatus.FinalConsumer => "finalConsumer",
        SaleRecipientTaxStatus.Registered => "registered",
        SaleRecipientTaxStatus.SmallTaxpayer => "smallTaxpayer",
        SaleRecipientTaxStatus.Exempt => "exempt",
        _ => null
    };

    private static string EscapeLike(string value) =>
        value.Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("%", "\\%", StringComparison.Ordinal)
            .Replace("_", "\\_", StringComparison.Ordinal);

    private sealed record CustomerOption(Guid Id, string Code, string Name);
    private sealed record FiscalCustomerOption(Guid Id, string Code, string Name,
        string? FiscalTaxStatus, string? FiscalDocumentNumber, string? FiscalAddress,
        string? FiscalLocality, string? FiscalProvince,string? Email=null,string? Phone=null,
        string? FiscalDocumentType=null,string? FiscalPostalCode=null,DateTimeOffset? ProfileUpdatedAtUtc=null,DateTimeOffset? ArcaUpdatedAtUtc=null);
    internal sealed record FiscalLookupResponse(string Source, Guid? CustomerId, string? CustomerCode,
        string? Name, string DocumentNumber, string? Address, string? Locality, string? Province,
        string? TaxStatus, string? Notice,string? Email=null,string? Phone=null,
        string? DocumentType=null,string? PostalCode=null,DateTimeOffset? ProfileUpdatedAtUtc=null,DateTimeOffset? ArcaUpdatedAtUtc=null,bool ProfileUpdatedFromArca=false);
    private sealed record AccountSale(Guid SaleId, DateTimeOffset ChargedAtUtc,
        decimal OriginalAmount, decimal OutstandingAmount);
    private sealed record CustomerAccountResponse(Guid CustomerId, string CustomerCode, string CustomerName,
        bool IsActive, bool CreditEnabled, decimal TotalDebt, decimal CreditAvailable,
        int SaleCount, int Page, IReadOnlyList<AccountSale> Sales);
}
