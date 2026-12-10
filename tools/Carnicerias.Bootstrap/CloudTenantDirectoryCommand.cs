using System.Text.Json.Nodes;
using Carnicerias.Infrastructure;
using Carnicerias.PlatformAccess;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Carnicerias.Bootstrap;

internal static class CloudTenantDirectoryCommand
{
    public static async Task<int> RunAsync(string[] args)
    {
        if (args is not [var operation, var installationPath] ||
            operation is not ("register-cloud-tenant" or "show-cloud-tenant")) return 2;
        try
        {
            if (!OperatingSystem.IsLinux()) throw new InvalidOperationException("CLOUD_LAB_LINUX_REQUIRED");
            var connectionFile = Environment.GetEnvironmentVariable("CARNICERIAS_CLOUD_OWNER_CONNECTION_FILE");
            if (connectionFile is null || !Path.IsPathFullyQualified(connectionFile))
                throw new InvalidOperationException("CLOUD_LAB_CONNECTION_REQUIRED");
            var connectionString = File.ReadAllText(connectionFile).Trim();
            var connection = new NpgsqlConnectionStringBuilder(connectionString);
            if (connection.Host != "db" || connection.Port != 5432 ||
                connection.Database != "carnicerias_saas_dev" || connection.Username != "carnicerias_saas_owner")
                throw new InvalidOperationException("CLOUD_LAB_TARGET_MISMATCH");
            var installation = JsonNode.Parse(await File.ReadAllTextAsync(installationPath))!;
            var tenantId = Guid.Parse(installation["tenantId"]!.GetValue<string>());
            var companyId = Guid.Parse(installation["companyId"]!.GetValue<string>());
            var code = installation["code"]!.GetValue<string>();
            var options = new DbContextOptionsBuilder<PlatformAccessDbContext>().UseNpgsql(connectionString).Options;
            await using var db = new PlatformAccessDbContext(options);
            var directory = new TenantDirectoryStore(db);
            TenantDirectoryEntry entry;
            if (operation == "register-cloud-tenant")
            {
                var company = await db.Companies.AsNoTracking().SingleAsync(x => x.Id == companyId && x.Code == code && x.IsActive);
                var cuit = await db.ArcaCompanySettings.AsNoTracking().Where(x => x.CompanyId == companyId)
                    .Select(x => x.IssuerCuit).SingleAsync();
                var schema = (await db.Database.GetAppliedMigrationsAsync()).LastOrDefault()
                    ?? throw new InvalidOperationException("CLOUD_LAB_SCHEMA_REQUIRED");
                var registration = new TenantDirectoryRegistration(tenantId, companyId, code, company.Name, cuit,
                    code.ToLowerInvariant() + "-runtime-connection", code.ToLowerInvariant() + "-data-protection", schema);
                using var resource = typeof(CloudTenantDirectoryCommand).Assembly
                    .GetManifestResourceStream("Carnicerias.Bootstrap.CloudTenantDirectory.sql")!;
                using var sql = new StreamReader(resource);
                // DDL contains PostgreSQL regex braces; execute the embedded text without composite formatting.
                await db.Database.OpenConnectionAsync();
                try
                {
                    await using var command = db.Database.GetDbConnection().CreateCommand();
                    command.CommandText = await sql.ReadToEndAsync();
                    await command.ExecuteNonQueryAsync();
                }
                finally { await db.Database.CloseConnectionAsync(); }
                entry = await directory.RegisterVerifiedAsync(registration, DateTimeOffset.UtcNow);
            }
            else
            {
                entry = await directory.FindByIdAsync(tenantId)
                    ?? throw new InvalidOperationException("TENANT_DIRECTORY_NOT_FOUND");
                if (entry.Registration.CompanyId != companyId || entry.Registration.Code != code)
                    throw new InvalidOperationException("TENANT_DIRECTORY_BINDING_MISMATCH");
            }
            Console.WriteLine($"Tenant {entry.Registration.Code}: {entry.Status}; revisión {entry.Revision}; esquema {entry.Registration.SchemaVersion}.");
            return 0;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            Console.Error.WriteLine("No se pudo completar la operación del directorio. No se reemplazan identidades ni se muestran secretos.");
            Console.Error.WriteLine(exception.GetType().Name);
            return 1;
        }
    }
}
