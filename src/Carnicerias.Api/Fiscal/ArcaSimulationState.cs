using System.Text.Json;
namespace Carnicerias.Api.Fiscal;
public sealed class ArcaSimulationConfigurationException():Exception("ARCA_SIMULATION_CONFIGURATION_INVALID");
/// <summary>Explicit startup company plus local lab switch; other companies never read its file.</summary>
public sealed class ArcaSimulationState(IWebHostEnvironment environment,IConfiguration configuration)
{
    private static readonly JsonSerializerOptions Options=new(JsonSerializerDefaults.Web);
    private readonly Guid company=Guid.TryParse(configuration["CARNICERIAS_ARCA_SIMULATION_COMPANY_ID"],out var id)?id:Guid.Empty;
    public bool IsDisconnected(Guid companyId)
    {
        if(company==Guid.Empty||companyId!=company)return false;
        try
        {
            var file=Path.Combine(environment.ContentRootPath,"appsettings.Simulation.Local.json");
            if(!File.Exists(file)||new FileInfo(file).Length>65536)throw new ArcaSimulationConfigurationException();
            var settings=JsonSerializer.Deserialize<Root>(File.ReadAllText(file),Options)?.ArcaSimulation;
            if(settings is null||settings.CompanyId!=company)throw new ArcaSimulationConfigurationException();
            return settings.Enabled&&settings.Disconnected;
        }
        catch(Exception error)when(error is IOException or JsonException or UnauthorizedAccessException)
        {throw new ArcaSimulationConfigurationException();}
    }
    public static bool IsDisconnected(string json,Guid companyId)
    {
        var config=JsonSerializer.Deserialize<Root>(json,Options)?.ArcaSimulation;
        return config is {Enabled:true,Disconnected:true}&&config.CompanyId==companyId&&companyId!=Guid.Empty;
    }
    private sealed record Root(Settings? ArcaSimulation);
    private sealed record Settings(bool Enabled,Guid CompanyId,bool Disconnected);
}
