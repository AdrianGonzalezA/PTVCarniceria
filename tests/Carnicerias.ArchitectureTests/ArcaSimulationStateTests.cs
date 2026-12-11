using Microsoft.Extensions.Configuration;
using Carnicerias.Api.Fiscal;
namespace Carnicerias.ArchitectureTests;
public sealed class ArcaSimulationStateTests
{
    [Fact]
    public void DisconnectsOnlyTheConfiguredCompanyWhenTheSwitchIsOn()
    {
        var company=Guid.NewGuid();
        var on=System.Text.Json.JsonSerializer.Serialize(new{ArcaSimulation=new{Enabled=true,CompanyId=company,Disconnected=true}});
        var off=System.Text.Json.JsonSerializer.Serialize(new{ArcaSimulation=new{Enabled=true,CompanyId=company,Disconnected=false}});
        var disabled=System.Text.Json.JsonSerializer.Serialize(new{ArcaSimulation=new{Enabled=false,CompanyId=company,Disconnected=true}});
        Assert.True(ArcaSimulationState.IsDisconnected(on,company));
        Assert.False(ArcaSimulationState.IsDisconnected(off,company));
        Assert.False(ArcaSimulationState.IsDisconnected(on,Guid.NewGuid()));
        Assert.False(ArcaSimulationState.IsDisconnected(disabled,company));
        Assert.False(ArcaSimulationState.IsDisconnected("{}",company));
    }
    [Fact]
    public void ACorruptLabFileDoesNotAffectAnotherCompanyAndFailsExplicitlyForTheLab()
    {
        var company=Guid.NewGuid();var folder=Path.Combine(Path.GetTempPath(),"ri-arca-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(folder);
        try
        {
            File.WriteAllText(Path.Combine(folder,"appsettings.Simulation.Local.json"),"{invalid");
            var config=new Microsoft.Extensions.Configuration.ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?>{{"CARNICERIAS_ARCA_SIMULATION_COMPANY_ID",company.ToString()}}).Build();
            var state=new ArcaSimulationState(new ProbeEnvironment{ContentRootPath=folder},config);
            Assert.False(state.IsDisconnected(Guid.NewGuid()));
            Assert.Throws<ArcaSimulationConfigurationException>(()=>state.IsDisconnected(company));
        }
        finally{Directory.Delete(folder,true);}
    }
    private sealed class ProbeEnvironment:Microsoft.AspNetCore.Hosting.IWebHostEnvironment
    {
        public string ApplicationName{get;set;}="test";public string EnvironmentName{get;set;}="test";
        public string ContentRootPath{get;set;}="";public string WebRootPath{get;set;}="";
        public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider{get;set;}=new Microsoft.Extensions.FileProviders.NullFileProvider();
        public Microsoft.Extensions.FileProviders.IFileProvider WebRootFileProvider{get;set;}=new Microsoft.Extensions.FileProviders.NullFileProvider();
    }

}
