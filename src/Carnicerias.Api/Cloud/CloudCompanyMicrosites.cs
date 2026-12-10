using System.Data.Common;

namespace Carnicerias.Api.Cloud;

public static class CloudCompanyMicrosites
{
    public static string RenderIndex(string template,string code)
    {
        if(!CloudTenantRoute.ValidCode(code))throw new ArgumentException("Invalid company site code.",nameof(code));
        var rootBase = template.Contains("<base href=\"/\">",StringComparison.Ordinal) ? "<base href=\"/\">" : "<base href=\"/\"/>";
        if(!template.Contains(rootBase,StringComparison.Ordinal))throw new InvalidOperationException("Microsite template requires root base href.");
        return template.Replace(rootBase,"<base href=\"/empresas/"+code+"/\">",StringComparison.Ordinal);
    }
    public static void UseCloudCompanyMicrosites(this WebApplication app)
    {
        var webRoot=Path.GetFullPath(app.Environment.WebRootPath!);
        var template=File.ReadAllText(Path.Combine(webRoot,"index.html"));
        app.Use(async(context,next)=>
        {
            if(!context.Request.Path.StartsWithSegments("/empresas",StringComparison.OrdinalIgnoreCase))
            {await next(context);return;}
            var pieces=(context.Request.Path.Value??"").Split('/',4);
            if(pieces.Length<3||pieces[1]!="empresas"||!CloudTenantRoute.ValidCode(pieces[2])||
                !HttpMethods.IsGet(context.Request.Method)&&!HttpMethods.IsHead(context.Request.Method))
            {context.Response.StatusCode=404;return;}
            var code=pieces[2];var site="/empresas/"+code;
            if(pieces.Length==3){context.Response.Redirect(site+"/"+context.Request.QueryString);return;}
            var remaining="/"+pieces[3];
            if(remaining.StartsWith("/superadmin",StringComparison.OrdinalIgnoreCase)||remaining.StartsWith("/api",StringComparison.OrdinalIgnoreCase))
            {context.Response.StatusCode=404;return;}
            if(Path.HasExtension(remaining)&&remaining!="/index.html")
            {
                var asset=Path.GetFullPath(Path.Combine(webRoot,remaining.TrimStart('/')));
                if(!asset.StartsWith(webRoot+Path.DirectorySeparatorChar,StringComparison.Ordinal)||!File.Exists(asset))
                {context.Response.StatusCode=404;return;}
                var originalPath=context.Request.Path;var originalBase=context.Request.PathBase;
                context.Request.Path=remaining;context.Request.PathBase=originalBase.Add(site);
                try{await next(context);}finally{context.Request.Path=originalPath;context.Request.PathBase=originalBase;}
                return;
            }
            try
            {
                var tenant=await context.RequestServices.GetRequiredService<ICloudTenantResolver>().ResolveAsync(code,context.RequestAborted);
                if(tenant is null){context.Response.StatusCode=404;return;}
            }
            catch(Exception error)when(error is DbException or IOException or InvalidOperationException or ArgumentException)
            {context.Response.StatusCode=503;return;}
            context.Response.ContentType="text/html; charset=utf-8";context.Response.Headers.CacheControl="no-store";
            if(!HttpMethods.IsHead(context.Request.Method))await context.Response.WriteAsync(RenderIndex(template,code),context.RequestAborted);
        });
    }
}
