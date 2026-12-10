using Carnicerias.Infrastructure;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Carnicerias.Bootstrap;

internal static class CloudIntegrationTransferCommand
{
    private static readonly Guid SourceCompany = Guid.Parse("102ee262-53e1-48ed-9756-7c2c84bccb44");
    private static readonly (string Table, string? Purpose)[] Tables =
    [
        ("platform_access.arca_company_settings", "Carnicerias.Arca.Pfx.v1"),
        ("platform_access.arca_registry_settings", "Carnicerias.Arca.Registry.Pfx.v1"),
        ("payments_cash.mercado_pago_gateway_settings", "Carnicerias.MercadoPago.Credentials.v1"),
        ("payments_cash.mercado_pago_register_settings", null)
    ];

    public static async Task<int> RunAsync(string[] args)
    {
        try
        {
            if (args is ["export-cloud-integrations", var publicKey, var output])
                await ExportAsync(publicKey, output);
            else if (args is ["import-cloud-integrations", var privateKey, var input, var installation, var keyDirectory, var sourceTerminal, var targetTerminal])
                await ImportAsync(privateKey, input, installation, keyDirectory, Guid.Parse(sourceTerminal), Guid.Parse(targetTerminal));
            else return 2;
            Console.WriteLine("Traslado de integraciones completado; no se imprimen credenciales.");
            return 0;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            Console.Error.WriteLine("Falló el traslado de integraciones. Revisar destino, claves y estado; no se imprimen secretos.");
            Console.Error.WriteLine(exception.GetType().Name);
            return 1;
        }
    }

    private static ServiceProvider Protection(string directory, string application, bool readOnly)
    {
        var services = new ServiceCollection();
        var protection = services.AddDataProtection().SetApplicationName(application)
            .PersistKeysToFileSystem(new DirectoryInfo(directory));
        if (readOnly) protection.DisableAutomaticKeyGeneration();
        return services.BuildServiceProvider();
    }

    private static async Task ExportAsync(string publicKeyPath, string outputPath)
    {
        var source = new NpgsqlConnectionStringBuilder(
            Environment.GetEnvironmentVariable("CARNICERIAS_CLOUD_SOURCE_CONNECTION_STRING"));
        if (source.Host != "127.0.0.1" || source.Port != 55433 || source.Database != "carnicerias_test_visual")
            throw new InvalidOperationException("Origen no autorizado.");
        source.Options = "-c default_transaction_read_only=on";
        await using var connection = new NpgsqlConnection(source.ConnectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync(System.Data.IsolationLevel.RepeatableRead);
        using var protection = Protection(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "ASP.NET", "DataProtection-Keys"), "Carnicerias.Fiscal", readOnly: true);
        var provider = protection.GetRequiredService<IDataProtectionProvider>();
        var bundle = new JsonObject();
        foreach (var (table, purpose) in Tables)
        {
            await using var command = new NpgsqlCommand($"SELECT to_jsonb(s)::text FROM {table} s WHERE \"CompanyId\"=@company", connection, transaction);
            command.Parameters.AddWithValue("company", SourceCompany);
            await using var reader = await command.ExecuteReaderAsync();
            var rows = new JsonArray();
            while (await reader.ReadAsync())
            {
                var row = JsonNode.Parse(reader.GetString(0))!.AsObject();
                if (purpose is not null) TransformSecrets(row, provider.CreateProtector(purpose), export: true);
                rows.Add(row);
            }
            bundle[table] = rows;
        }
        var plain = JsonSerializer.SerializeToUtf8Bytes(bundle);
        try
        {
            using var destination = RSA.Create();
            destination.ImportFromPem(await File.ReadAllTextAsync(publicKeyPath));
            var transfer = CloudIntegrationEnvelope.Seal(plain, destination);
            await using var file = new FileStream(outputPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            await JsonSerializer.SerializeAsync(file, transfer);
        }
        finally { CryptographicOperations.ZeroMemory(plain); }
        await transaction.CommitAsync();
    }

    private static async Task ImportAsync(string privateKeyPath, string inputPath, string installationPath, string keyDirectory, Guid sourceTerminal, Guid targetTerminal)
    {
        var connectionString = File.ReadAllText(Environment.GetEnvironmentVariable("CARNICERIAS_CLOUD_OWNER_CONNECTION_FILE")
            ?? throw new InvalidOperationException("Falta el destino."));
        var target = new NpgsqlConnectionStringBuilder(connectionString);
        if (target.Host != "db" || target.Port != 5432 || target.Database != "carnicerias_saas_dev" ||
            target.Username != "carnicerias_saas_owner")
            throw new InvalidOperationException("Destino no autorizado.");
        var installation = JsonNode.Parse(await File.ReadAllTextAsync(installationPath))!;
        var companyId = Guid.Parse(installation["companyId"]!.GetValue<string>());
        var tenantId = Guid.Parse(installation["tenantId"]!.GetValue<string>());
        var firstTerminal = installation["terminals"]!.AsArray().Single(t =>
            Guid.Parse(t!["terminalId"]!.GetValue<string>()) == targetTerminal)!;
        var options = new DbContextOptionsBuilder<PlatformAccessDbContext>().UseNpgsql(target.ConnectionString).Options;
        await using (var db = new PlatformAccessDbContext(options))
            await CloudLabInstallation.ValidateAsync(db, installation);
        using var destination = RSA.Create();
        destination.ImportFromPem(await File.ReadAllTextAsync(privateKeyPath));
        var encrypted = JsonSerializer.Deserialize<CloudEncryptedTransfer>(await File.ReadAllTextAsync(inputPath))
            ?? throw new CryptographicException("Traslado inválido.");
        var plain = CloudIntegrationEnvelope.Open(encrypted, destination);
        try
        {
            var bundle = JsonNode.Parse(plain)!.AsObject();
            foreach (var (table, purpose) in Tables)
                if (purpose is not null && bundle[table]!.AsArray().Count != 1)
                    throw new InvalidOperationException("Traslado incompleto o ambiguo.");
            var registers = bundle["payments_cash.mercado_pago_register_settings"]!.AsArray();
            var selectedRegister = registers.Single(r => Guid.Parse(r!["PosTerminalId"]!.GetValue<string>()) == sourceTerminal)!.DeepClone();
            bundle["payments_cash.mercado_pago_register_settings"] = new JsonArray(selectedRegister);
            foreach (var (table, required) in new[] { (Tables[0].Table, "ProtectedPfx"), (Tables[1].Table, "ProtectedPfx"), (Tables[2].Table, "ProtectedAccessToken") })
                if (string.IsNullOrWhiteSpace(bundle[table]!.AsArray()[0]![required]?.GetValue<string>()))
                    throw new InvalidOperationException("Falta una credencial requerida.");
            var transferHash = Convert.ToHexString(SHA256.HashData(
                System.Text.Encoding.UTF8.GetBytes(await File.ReadAllTextAsync(inputPath) + sourceTerminal + targetTerminal))).ToLowerInvariant();
            using var protection = Protection(keyDirectory, "Carnicerias.Cloud." + tenantId, readOnly: false);
            var provider = protection.GetRequiredService<IDataProtectionProvider>();
            await using var connection = new NpgsqlConnection(target.ConnectionString);
            await connection.OpenAsync();
            await using var transaction = await connection.BeginTransactionAsync();
            await using var marker = new NpgsqlCommand("SELECT \"IntegrationTransferHash\" FROM saas_control.tenant_installations WHERE \"TenantId\"=@tenant AND \"CompanyId\"=@company FOR UPDATE", connection, transaction);
            marker.Parameters.AddWithValue("tenant", tenantId); marker.Parameters.AddWithValue("company", companyId);
            var applied = await marker.ExecuteScalarAsync();
            if (applied is string previousHash)
            {
                if (previousHash != transferHash) throw new InvalidOperationException("Ya existe otro traslado; no se reemplaza.");
                await VerifyProtectedRowsAsync(connection, transaction, provider, companyId);
                await transaction.CommitAsync();
                return;
            }
            if (applied is null) throw new InvalidOperationException("Instalación no encontrada.");
            await using var actorCommand = new NpgsqlCommand(
                "SELECT \"Id\" FROM platform_access.users WHERE \"CompanyId\"=@company AND \"Username\"='admin'", connection, transaction);
            actorCommand.Parameters.AddWithValue("company", companyId);
            var actorId = (Guid)(await actorCommand.ExecuteScalarAsync()
                ?? throw new InvalidOperationException("Administrador no encontrado."));
            foreach (var (table, purpose) in Tables)
            {
                foreach (var node in bundle[table]!.AsArray())
                {
                    var row = node!.AsObject();
                    if (row["CompanyId"]!.GetValue<string>() != SourceCompany.ToString())
                        throw new InvalidOperationException("Empresa de origen inesperada.");
                    row["CompanyId"] = companyId.ToString();
                    row["UpdatedByUserId"] = actorId.ToString();
                    row["UpdatedAtUtc"] = DateTimeOffset.UtcNow;
                    if (purpose is not null) TransformSecrets(row, provider.CreateProtector(purpose), export: false);
                    if (table == "payments_cash.mercado_pago_register_settings")
                    {
                        row["BranchId"] = firstTerminal["branchId"]!.GetValue<string>();
                        row["PosTerminalId"] = firstTerminal["terminalId"]!.GetValue<string>();
                    }
                    // Sólo tablas de la lista fija. Sin UPSERT: no reemplazar configuración de una instalación en uso.
                    await using var insert = new NpgsqlCommand(
                        $"INSERT INTO {table} SELECT (jsonb_populate_record(NULL::{table}, @row::jsonb)).*", connection, transaction);
                    insert.Parameters.AddWithValue("row", row.ToJsonString());
                    await insert.ExecuteNonQueryAsync();
                }
            }
            await VerifyProtectedRowsAsync(connection, transaction, provider, companyId);
            await using var markApplied = new NpgsqlCommand("UPDATE saas_control.tenant_installations SET \"IntegrationTransferHash\"=@hash WHERE \"TenantId\"=@tenant", connection, transaction);
            markApplied.Parameters.AddWithValue("hash", transferHash); markApplied.Parameters.AddWithValue("tenant", tenantId);
            await markApplied.ExecuteNonQueryAsync();
            await transaction.CommitAsync();
        }
        finally { CryptographicOperations.ZeroMemory(plain); }
    }


    private static async Task VerifyProtectedRowsAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, IDataProtectionProvider provider, Guid companyId)
    {
        foreach (var (table, purpose) in Tables)
        {
            if (purpose is null) continue;
            await using var command = new NpgsqlCommand($"SELECT to_jsonb(s)::text FROM {table} s WHERE \"CompanyId\"=@company", connection, transaction);
            command.Parameters.AddWithValue("company", companyId);
            var json = await command.ExecuteScalarAsync() as string ?? throw new InvalidOperationException("Falta integración importada.");
            var row = JsonNode.Parse(json)!.AsObject();
            foreach (var (name, value) in row)
            {
                if (!name.StartsWith("Protected", StringComparison.Ordinal) || value is null) continue;
                var clear = provider.CreateProtector(purpose).Unprotect(Convert.FromHexString(value.GetValue<string>()[2..]));
                CryptographicOperations.ZeroMemory(clear);
            }
        }
    }

    private static void TransformSecrets(JsonObject row, IDataProtector protector, bool export)
    {
        foreach (var (name, node) in row.ToArray())
        {
            if (!name.StartsWith("Protected", StringComparison.Ordinal) || node is null) continue;
            var bytes = export ? Convert.FromHexString(node.GetValue<string>()[2..])
                : Convert.FromBase64String(node.GetValue<string>());
            try
            {
                if (export)
                {
                    var clear = protector.Unprotect(bytes);
                    try { row[name] = Convert.ToBase64String(clear); }
                    finally { CryptographicOperations.ZeroMemory(clear); }
                }
                else row[name] = "\\x" + Convert.ToHexString(protector.Protect(bytes)).ToLowerInvariant();
            }
            finally { CryptographicOperations.ZeroMemory(bytes); }
        }
    }
}
