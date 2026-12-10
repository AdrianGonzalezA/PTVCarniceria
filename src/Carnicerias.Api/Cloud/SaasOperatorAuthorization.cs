using Carnicerias.Infrastructure;

namespace Carnicerias.Api.Cloud;

public sealed class SaasOperatorAuthorization(SaasControlStore store, TimeProvider time) : IEndpointFilter
{
    public const string CookieName="carnicerias.saas.operator";
    public const string CookiePath="/superadmin/api";
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var httpContext=context.HttpContext;
        httpContext.Response.Headers.CacheControl="no-store";
        var session=await store.FindOperatorSessionAsync(httpContext.Request.Cookies[CookieName],time.GetUtcNow(),httpContext.RequestAborted);
        if(session is null)return Results.Json(new {error=new {code="OPERATOR_NOT_AUTHENTICATED",message="Ingresá como SuperAdmin."}},statusCode:401);
        httpContext.Items[typeof(SaasOperatorSession)]=session;
        return await next(context);
    }
    public static SaasOperatorSession Current(HttpContext context)=>(SaasOperatorSession)context.Items[typeof(SaasOperatorSession)]!;
    public static bool AllowedOrigin(HttpContext context)
    {
        var supplied=context.Request.Headers.Origin.ToString();
        if(string.IsNullOrEmpty(supplied))return true;
        return Uri.TryCreate(supplied,UriKind.Absolute,out var origin)&&
            Uri.TryCreate(context.Request.Scheme+"://"+context.Request.Host,UriKind.Absolute,out var own)&&
            origin.Scheme==own.Scheme&&origin.Host==own.Host&&origin.Port==own.Port&&origin.UserInfo.Length==0&&
            origin.AbsolutePath=="/"&&origin.Query.Length==0&&origin.Fragment.Length==0;
    }
}
