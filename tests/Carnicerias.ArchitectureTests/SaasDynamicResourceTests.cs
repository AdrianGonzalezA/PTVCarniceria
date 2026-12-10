using System.Text.Json;
using Carnicerias.Api.Cloud;
using Carnicerias.PlatformAccess;

namespace Carnicerias.ArchitectureTests;

public sealed class SaasDynamicResourceTests
{
    [Fact]
    public void DynamicResourceMustMatchGeneratedTenantDatabaseRoleAndPaths()
    {
        var entry=Entry();var names=SaasTenantResourceNames.For(entry.TenantId);
        var directory=Path.GetFullPath("test-dynamic-resources");var keys=Path.GetFullPath("test-dynamic-keys");
        var loader=new CloudTenantDynamicResources(directory,keys);
        var settings=loader.Resolve(entry,path=>path.EndsWith(".json",StringComparison.Ordinal)
            ?Manifest(entry,directory,keys):"Host=db;Database="+names.Database+";Username="+names.RuntimeRole+";Password=fake");
        Assert.Equal(entry.TenantId,settings.TenantId);Assert.False(settings.IntegrationsEnabled);
        Assert.Throws<InvalidOperationException>(()=>loader.Resolve(entry,path=>path.EndsWith(".json",StringComparison.Ordinal)
            ?Manifest(entry,directory,keys):"Host=db;Database=carnicerias_saas_dev;Username=carnicerias_saas_app;Password=fake"));
    }
    [Fact]
    public void ManifestCannotRedirectSecretReadOutsideItsOwnedDirectory()
    {
        var entry=Entry();var directory=Path.GetFullPath("test-dynamic-resources");var keys=Path.GetFullPath("test-dynamic-keys");
        var loader=new CloudTenantDynamicResources(directory,keys);var reads=0;
        Assert.Throws<InvalidOperationException>(()=>loader.Resolve(entry,path=>
        {reads++;return Manifest(entry,directory,keys).Replace(".connection",".unexpected",StringComparison.Ordinal);}));
        Assert.Equal(1,reads);
    }
    private static TenantDirectoryRegistration Entry()
    {
        var id=Guid.NewGuid();var names=SaasTenantResourceNames.For(id);
        return new(id,Guid.NewGuid(),"PILOTO","Empresa piloto","20000000001",names.ConnectionReference,names.KeyReference,"20261207210306_AllowPieceSaleReturnEvents");
    }
    private static string Manifest(TenantDirectoryRegistration entry,string directory,string keys)=>JsonSerializer.Serialize(new
    {tenantId=entry.TenantId,resource=new CloudTenantResource(entry.ConnectionSecretReference,Path.Combine(directory,entry.TenantId.ToString("N")+".connection"),
        entry.DataProtectionKeyReference,Path.Combine(keys,entry.TenantId.ToString("N")),false)},JsonSerializerOptions.Web);
}
