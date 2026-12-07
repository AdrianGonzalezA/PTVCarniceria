using System.Data;
using Carnicerias.Api.Contracts;
using Carnicerias.Api.Security;
using Carnicerias.Infrastructure;
using Carnicerias.PlatformAccess;
using Microsoft.EntityFrameworkCore;
using Npgsql;
namespace Carnicerias.Api.Organization;

public static class CompanyProfileEndpoints
{
    public static IEndpointRouteBuilder MapCompanyProfileEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group=endpoints.MapGroup("/api/admin/company-profile")
            .RequireOperationalPermission(PlatformPermissionCatalog.OrganizationManage);
        group.MapGet("",GetAsync); group.MapPut("",SaveAsync); return endpoints;
    }
    private static async Task<IResult> GetAsync(PlatformAccessDbContext db,OperationalContextAccessor accessor,
        HttpContext http,CancellationToken ct)
    {
        http.Response.Headers.CacheControl="no-store";
        return Results.Ok(await ReadAsync(db,accessor.Context.CompanyId,ct));
    }
    private static async Task<IResult> SaveAsync(ProfileRequest? request,PlatformAccessDbContext db,
        OperationalContextAccessor accessor,TimeProvider time,HttpContext http,CancellationToken ct)
    {
        var origin=http.Request.Headers.Origin.ToString();
        if(!string.IsNullOrEmpty(origin) && !RequestOriginValidator.IsAllowed(origin,http.Request)) return Error(403,"CSRF_REJECTED");
        if(request is null || string.IsNullOrWhiteSpace(request.CompanyName) || request.CompanyName.Length>200 ||
            request.CompanyName.Any(char.IsControl)) return Error(400,"VALIDATION_ERROR");
        var context=accessor.Context;
        try
        {
            await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable,ct);
            var company=await db.Companies.SingleOrDefaultAsync(c=>c.Id==context.CompanyId && c.IsActive,ct);
            if(company is null) return Error(404,"COMPANY_NOT_FOUND");
            var profile=await db.CompanyPresentations.SingleOrDefaultAsync(p=>p.CompanyId==context.CompanyId,ct);
            if(profile?.UpdatedAtUtc!=request.ExpectedUpdatedAtUtc) return Error(409,"COMPANY_PROFILE_CHANGED");
            var now=time.GetUtcNow(); now=new DateTimeOffset(now.Ticks-now.Ticks%10,TimeSpan.Zero);
            if(profile is null)
            {
                profile=new CompanyPresentation(context.CompanyId,request.DisplayName??company.Name,request.Address,request.Phone,
                    request.Email,request.Website,request.ScreenLogoDataUrl,request.PrintLogoDataUrl,context.UserId,now);
                db.CompanyPresentations.Add(profile);
            }
            else profile.Update(request.DisplayName??company.Name,request.Address,request.Phone,request.Email,request.Website,
                request.ScreenLogoDataUrl,request.PrintLogoDataUrl,context.UserId,now);
            company.Rename(request.CompanyName);
            await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
            http.Response.Headers.CacheControl="no-store";
            return Results.Ok(await ReadAsync(db,context.CompanyId,ct));
        }
        catch(ArgumentException) { return Error(400,"INVALID_COMPANY_PROFILE"); }
        catch(DbUpdateConcurrencyException) { return Error(409,"COMPANY_PROFILE_CHANGED"); }
        catch(PostgresException e) when(e.SqlState is "40001" or "40P01") { return Error(409,"COMPANY_PROFILE_CHANGED"); }
        catch(DbUpdateException e) when(e.InnerException is PostgresException { SqlState: "23505" or "40001" or "40P01" })
        { return Error(409,"COMPANY_PROFILE_CHANGED"); }
    }
    private static async Task<ProfileResponse> ReadAsync(PlatformAccessDbContext db,Guid id,CancellationToken ct)
    {
        var company=await db.Companies.AsNoTracking().SingleAsync(c=>c.Id==id,ct);
        var p=await db.CompanyPresentations.AsNoTracking().SingleOrDefaultAsync(p=>p.CompanyId==id,ct);
        var fiscal=await db.ArcaCompanySettings.AsNoTracking().Where(s=>s.CompanyId==id)
            .Select(s=>new FiscalSummary(s.IssuerName,s.IssuerCuit,s.IssuerAddress,s.IssuerIibb,s.IssuerActivityStartDate)).SingleOrDefaultAsync(ct);
        return new ProfileResponse(id,company.Code,company.Name,p?.DisplayName??company.Name,p?.Address,p?.Phone,p?.Email,p?.Website,
            p?.ScreenLogoDataUrl,p?.PrintLogoDataUrl,p?.UpdatedAtUtc,fiscal);
    }
    public static async Task<CompanyBrandingResponse?> BrandAsync(PlatformAccessDbContext db,Guid id,CancellationToken ct)
    {
        var name=await db.Companies.AsNoTracking().Where(c=>c.Id==id && c.IsActive).Select(c=>c.Name).SingleOrDefaultAsync(ct);
        if(name is null) return null;
        var p=await db.CompanyPresentations.AsNoTracking().Where(p=>p.CompanyId==id)
            .Select(p=>new CompanyBrandingResponse(id,p.DisplayName,p.ScreenLogoDataUrl,p.PrintLogoDataUrl,p.Address,p.Phone)).SingleOrDefaultAsync(ct);
        return p??new CompanyBrandingResponse(id,name,null,null,null,null);
    }
    private static IResult Error(int status,string code)=>Results.Json(new ErrorResponse(new ApiError(code,"No se pudo guardar la empresa",[])),statusCode:status);
    public sealed record ProfileRequest(string? CompanyName,string? DisplayName,string? Address,string? Phone,string? Email,
        string? Website,string? ScreenLogoDataUrl,string? PrintLogoDataUrl,DateTimeOffset? ExpectedUpdatedAtUtc);
    public sealed record ProfileResponse(Guid CompanyId,string CompanyCode,string CompanyName,string DisplayName,string? Address,
        string? Phone,string? Email,string? Website,string? ScreenLogoDataUrl,string? PrintLogoDataUrl,DateTimeOffset? UpdatedAtUtc,FiscalSummary? Fiscal);
    public sealed record FiscalSummary(string Name,string Cuit,string Address,string? Iibb,DateOnly? ActivityStartDate);
}
