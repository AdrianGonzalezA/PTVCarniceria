using Carnicerias.Api.Cloud;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;

namespace Carnicerias.ArchitectureTests;

public sealed class SaasOperatorBoundaryTests
{
    [Fact]
    public void OperatorPortalRequiresIndependentControlRole()
    {
        var values=new Dictionary<string,string?>{["SaasOperator:Enabled"]="true",["CloudTenant:RoutingEnabled"]="true",
            ["SaasOperator:ConnectionStringFile"]=Path.GetFullPath("control.connection")};
        var config=new ConfigurationBuilder().AddInMemoryCollection(values).Build();
        Assert.Throws<InvalidOperationException>(()=>SaasOperatorSettings.FromConfiguration(config,
            _=>"Host=db;Database=carnicerias_saas_dev;Username=carnicerias_saas_app;Password=fake"));
        Assert.NotNull(SaasOperatorSettings.FromConfiguration(config,
            _=>"Host=db;Database=carnicerias_saas_dev;Username=carnicerias_saas_control_api;Password=fake"));
    }
    [Theory]
    [InlineData("https://example.test:18444",true)]
    [InlineData("https://example.test:18445",false)]
    [InlineData("http://example.test:18444",false)]
    [InlineData("https://other.test:18444",false)]
    public void OperatorMutationChecksExactOriginIncludingPort(string origin,bool expected)
    {
        var context=new DefaultHttpContext();context.Request.Scheme="https";context.Request.Host=new("example.test",18444);
        context.Request.Headers.Origin=origin;Assert.Equal(expected,SaasOperatorAuthorization.AllowedOrigin(context));
    }
    [Fact]
    public void OperatorCookieDoesNotOverlapBusinessSessionPath()
    {
        Assert.Equal("/superadmin/api",SaasOperatorAuthorization.CookiePath);
        Assert.NotEqual(Carnicerias.Api.Sessions.SessionEndpoints.CookieName,SaasOperatorAuthorization.CookieName);
    }
}
