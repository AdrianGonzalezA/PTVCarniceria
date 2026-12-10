using System.Data.Common;
using System.Text;
using Carnicerias.Infrastructure;
using Carnicerias.PlatformAccess;
using Npgsql;

namespace Carnicerias.Api.Cloud;

public static class SaasOperatorEndpoints
{
    public static void MapSaasOperatorEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var api=endpoints.MapGroup("/superadmin/api").AddEndpointFilter(async(context,next)=>
        {
            context.HttpContext.Response.Headers.CacheControl="no-store";
            try{return await next(context);}
            catch(DbException){return Error(503,"CONTROL_UNAVAILABLE","No se pudo acceder a la administración SaaS.");}
        });
        api.MapGet("/capabilities",()=>Results.Ok(new{enabled=true}));
        api.MapPost("/sessions",LoginAsync).RequireRateLimiting("saas-operator-login");
        var secured=api.MapGroup("").AddEndpointFilter<SaasOperatorAuthorization>();
        secured.MapGet("/sessions/current",(HttpContext context)=>Results.Ok(SaasOperatorAuthorization.Current(context)));
        secured.MapDelete("/sessions/current",LogoutAsync);
        secured.MapGet("/tenants",async(SaasControlStore store,CancellationToken ct)=>Results.Ok(await store.ListTenantsAsync(ct)));
        secured.MapGet("/tenants/{tenantId:guid}/structure",async(Guid tenantId,SaasTenantInspector inspector,CancellationToken ct)=>
        {
            try { var structure=await inspector.StructureAsync(tenantId,ct); return structure is null?Results.NotFound():Results.Ok(structure); }
            catch(InvalidOperationException){return Error(503,"TENANT_UNAVAILABLE");}
        });
        secured.MapPost("/tenants",CreateAsync);
        secured.MapPost("/tenants/{requestId:guid}/retry",RetryAsync);
    }
    private static async Task<IResult> LoginAsync(LoginRequest? request,SaasControlStore store,IPasswordHasher hasher,
        TimeProvider time,HttpContext context,CancellationToken ct)
    {
        if(!SaasOperatorAuthorization.AllowedOrigin(context))return Error(403,"CSRF_REJECTED");
        if(request is null||string.IsNullOrWhiteSpace(request.Credential)||request.Credential.Length>100||
            string.IsNullOrWhiteSpace(request.Password)||Encoding.UTF8.GetByteCount(request.Password)>1024)return Error(400,"VALIDATION_ERROR");
        var created=await store.LoginOperatorAsync(request.Credential,request.Password,hasher,time.GetUtcNow(),ct);
        if(created is null)return Error(401,"OPERATOR_AUTHENTICATION_FAILED","Usuario o contraseña de SuperAdmin incorrectos.");
        context.Response.Cookies.Append(SaasOperatorAuthorization.CookieName,created.Credential,new CookieOptions
        {HttpOnly=true,Secure=true,SameSite=SameSiteMode.Strict,Path=SaasOperatorAuthorization.CookiePath,Expires=created.Session.ExpiresAtUtc});
        return Results.Ok(created.Session);
    }
    private static async Task<IResult> LogoutAsync(SaasControlStore store,TimeProvider time,HttpContext context,CancellationToken ct)
    {
        if(!SaasOperatorAuthorization.AllowedOrigin(context))return Error(403,"CSRF_REJECTED");
        await store.RevokeOperatorSessionAsync(context.Request.Cookies[SaasOperatorAuthorization.CookieName]!,time.GetUtcNow(),ct);
        context.Response.Cookies.Delete(SaasOperatorAuthorization.CookieName,new CookieOptions
        {HttpOnly=true,Secure=true,SameSite=SameSiteMode.Strict,Path=SaasOperatorAuthorization.CookiePath});
        return Results.NoContent();
    }
    private static async Task<IResult> CreateAsync(CreateTenantRequest? request,SaasControlStore store,IPasswordHasher hasher,
        TimeProvider time,HttpContext context,CancellationToken ct)
    {
        if(!SaasOperatorAuthorization.AllowedOrigin(context))return Error(403,"CSRF_REJECTED");
        if(request is null||string.IsNullOrWhiteSpace(request.AdminPassword)||request.AdminPassword.Length<12||
            Encoding.UTF8.GetByteCount(request.AdminPassword)>1024)return Error(400,"VALIDATION_ERROR","La contraseña inicial requiere al menos 12 caracteres.");
        SaasTenantSpecification spec;
        try{spec=new(request.RequestId,Guid.NewGuid(),Guid.NewGuid(),request.Name,request.Code,request.IssuerCuit,
            request.AdminUsername,request.AdminEmail,hasher.Hash(request.AdminPassword),SaasOperatorAuthorization.Current(context).OperatorId);}
        catch(ArgumentException){return Error(400,"VALIDATION_ERROR","Revisá CUIT, nombre, código y datos del administrador.");}
        try
        {
            var job=await store.EnqueueAsync(spec,hasher,request.AdminPassword,time.GetUtcNow(),ct);
            return Results.Json(new{requestId=job.Specification.RequestId,tenantId=job.Specification.TenantId,
                companyId=job.Specification.CompanyId,code=job.Specification.Code,status=job.Status},statusCode:202);
        }
        catch(InvalidOperationException error)when(error.Message is "IDEMPOTENCY_KEY_REUSED" or "TENANT_IDENTITY_ALREADY_RESERVED")
        {return Error(409,error.Message,"El código o CUIT ya está registrado, o cambió el contenido de esta solicitud.");}
        catch(PostgresException error)when(error.SqlState==PostgresErrorCodes.UniqueViolation)
        {return Error(409,"TENANT_IDENTITY_ALREADY_RESERVED","El código o CUIT ya está reservado.");}
    }
    private static async Task<IResult> RetryAsync(Guid requestId,SaasControlStore store,TimeProvider time,HttpContext context,CancellationToken ct)
    {
        if(!SaasOperatorAuthorization.AllowedOrigin(context))return Error(403,"CSRF_REJECTED");
        return await store.RetryAsync(requestId,SaasOperatorAuthorization.Current(context).OperatorId,time.GetUtcNow(),ct)
            ?Results.Accepted():Error(409,"PROVISIONING_RETRY_UNAVAILABLE","Sólo se puede reintentar un alta con error.");
    }
    private static IResult Error(int status,string code,string message="No se pudo completar la solicitud.")
        =>Results.Json(new{error=new{code,message}},statusCode:status);
    private sealed record LoginRequest(string Credential,string Password);
    private sealed record CreateTenantRequest(Guid RequestId,string Name,string Code,string IssuerCuit,string AdminUsername,string AdminEmail,string AdminPassword);
}
