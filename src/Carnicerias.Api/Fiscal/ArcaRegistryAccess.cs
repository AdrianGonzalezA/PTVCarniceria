namespace Carnicerias.Api.Fiscal;

public sealed record ArcaRegistryQuery(ArcaRegistryLookupResult Lookup, string Environment);

public sealed class ArcaRegistryAccess(ArcaRegistrySettingsResolver productionSettings, ArcaSettingsResolver homologationSettings,
    ArcaProductionRegistryTicketProvider productionTickets, ArcaHomologationTicketProvider homologationTickets, ArcaRegistryClient registry)
{
    public async Task<ArcaRegistryQuery> LookupAsync(Guid companyId, string cuit, CancellationToken ct)
    {
        using var production = await productionSettings.ResolveEnabledAsync(companyId, ct);
        if (production is not null) return await QueryProductionAsync(production, cuit, ct);
        var settings = await homologationSettings.ResolveAsync(companyId, ct);
        if (!settings.IsConfigured) throw new InvalidOperationException("ARCA_HOMO_NOT_CONFIGURED");
        var ticket = await homologationTickets.GetAsync(settings, ArcaWsaaClient.RegistryService, ct);
        return new(await registry.LookupAsync(ticket, cuit, ct), "homologation");
    }
    public async Task<ArcaRegistryQuery> LookupProductionAsync(Guid companyId, string cuit, CancellationToken ct)
    {
        using var settings = await productionSettings.ResolveEnabledAsync(companyId, ct)
            ?? throw new ArcaRegistryConfigurationException("REGISTRY_PRODUCTION_NOT_ENABLED");
        return await QueryProductionAsync(settings, cuit, ct);
    }
    private async Task<ArcaRegistryQuery> QueryProductionAsync(ArcaRegistryRuntimeSettings settings, string cuit, CancellationToken ct)
    {
        var ticket = await productionTickets.GetAsync(settings, ct);
        return new(await registry.LookupProductionAsync(ticket, cuit, ct), "production");
    }
}
