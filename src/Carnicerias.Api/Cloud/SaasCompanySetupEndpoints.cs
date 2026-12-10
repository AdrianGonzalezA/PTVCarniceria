using Carnicerias.Api.Contracts;
using Carnicerias.PlatformAccess;
using Carnicerias.Api.Organization;
using Carnicerias.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Carnicerias.Api.Cloud;

public static class SaasCompanySetupEndpoints
{
    public static void MapSaasCompanySetupEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/company-site",async(PlatformAccessDbContext db,CloudTenantRequestContext binding,CancellationToken ct)=>
        {
            var brand=await CompanyProfileEndpoints.BrandAsync(db,binding.Tenant.CompanyId,ct);
            return Results.Ok(new{code=binding.Tenant.Code,branding=brand is null?null:
                new CompanyBrandingResponse(brand.CompanyId,brand.DisplayName,brand.ScreenLogoDataUrl,null,null,null)});
        });
        endpoints.MapGet("/api/company-setup",async(PlatformAccessDbContext db,SessionAuthenticationService sessions,
            CloudTenantRequestContext binding,HttpContext context,CancellationToken ct)=>
        {
            if(!await IsAdministratorAsync(db,sessions,binding,context,ct))return Error(403,"COMPANY_ADMINISTRATOR_REQUIRED");
            var company=await db.Companies.AsNoTracking().SingleAsync(c=>c.Id==binding.Tenant.CompanyId,ct);
            return Results.Ok(new{companyId=company.Id,name=company.Name,canCreateFirstBranch=!await db.Branches.AnyAsync(ct)});
        });
        endpoints.MapPost("/api/company-setup/branches",CreateFirstBranchAsync);
    }
    private static async Task<IResult> CreateFirstBranchAsync(FirstBranchRequest? request,PlatformAccessDbContext db,
        SessionAuthenticationService sessions,CloudTenantRequestContext binding,HttpContext context,CancellationToken ct)
    {
        if(!SaasOperatorAuthorization.AllowedOrigin(context))return Error(403,"CSRF_REJECTED");
        if(request is null||string.IsNullOrWhiteSpace(request.Name)||request.Name.Trim().Length>200||request.Name.Any(char.IsControl))
            return Error(400,"VALIDATION_ERROR");
        if(!await IsAdministratorAsync(db,sessions,binding,context,ct))return Error(403,"COMPANY_ADMINISTRATOR_REQUIRED");
        await using var transaction=await db.Database.BeginTransactionAsync(ct);
        var companyId=binding.Tenant.CompanyId;
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(1128352846,{companyId.GetHashCode()})",ct);
        if(await db.Branches.AnyAsync(ct))return Error(409,"COMPANY_ALREADY_CONFIGURED");
        var branch=new Branch(companyId,request.Name);db.Branches.Add(branch);
        var priceList=await db.PriceLists.FirstOrDefaultAsync(p=>p.CompanyId==companyId,ct);
        if(priceList is not null)db.BranchPriceLists.Add(new BranchPriceList(companyId,branch.Id,priceList.Id));
        await db.SaveChangesAsync(ct);await transaction.CommitAsync(ct);
        return Results.Json(new{companyId,branchId=branch.Id,name=branch.Name},statusCode:201);
    }
    private static async Task<bool> IsAdministratorAsync(PlatformAccessDbContext db,SessionAuthenticationService sessions,
        CloudTenantRequestContext binding,HttpContext context,CancellationToken ct)
    {
        var current=await sessions.FindActiveAsync(CloudTenantSessionCookies.Read(context),ct);
        if(current is null||current.Session.PosTerminalId is not null||current.Session.CompanyId!=binding.Tenant.CompanyId)return false;
        return await db.UserAssignments.AnyAsync(a=>a.UserId==current.User.Id&&a.CompanyId==binding.Tenant.CompanyId&&a.BranchId==null&&
            db.Roles.Any(r=>r.Id==a.RoleId&&r.Code=="administrator"),ct);
    }
    private static IResult Error(int status,string code)=>Results.Json(new{error=new{code,message="No se pudo configurar la empresa."}},statusCode:status);
    private sealed record FirstBranchRequest(string Name);
}
