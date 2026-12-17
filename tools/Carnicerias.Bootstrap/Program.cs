using Carnicerias.Bootstrap;

return args.FirstOrDefault() switch
{
    "export-company-saas" or "import-company-saas" or "move-clover-saas" => await CompanyMigrationCommand.RunAsync(args),
    "create-terminal" or "list-branches" => await TerminalProvisionCommand.RunAsync(args),
    "export-cloud-integrations" or "import-cloud-integrations" => await CloudIntegrationTransferCommand.RunAsync(args),
    "register-cloud-tenant" or "show-cloud-tenant" => await CloudTenantDirectoryCommand.RunAsync(args),
    "probe-saas-provisioner" => await SaasProvisionerCommand.ProbeAsync(),
    "run-saas-provisioner" => await SaasProvisionerCommand.RunAsync(args.Contains("--once", StringComparer.Ordinal)),
    "setup-saas-control" => await SaasControlSetupCommand.RunAsync(),
    "seed-cloud-lab" => await CloudLabSeedCommand.RunAsync(args),
    "seed-pos-visual" => await VisualPosSeedCommand.RunAsync(args),
    "reset-visual-passwords" => await VisualPasswordResetCommand.RunAsync(args),
    "create-superadmin" => await ManufacturerBootstrapCommand.RunAsync(args),
    "create-company-admin" => await CompanyAdminBootstrapCommand.RunAsync(args),
    _ => await UnsupportedCommandAsync()
};

static Task<int> UnsupportedCommandAsync()
{
    Console.Error.WriteLine("Comando no disponible. Creá el primer superadmin con create-superadmin; las empresas se crean desde su interfaz.");
    return Task.FromResult(2);
}
