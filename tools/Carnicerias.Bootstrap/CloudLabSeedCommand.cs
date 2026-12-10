using System.Text.Json.Nodes;
using System.Text.Json;
using Carnicerias.Infrastructure;
using Carnicerias.PlatformAccess;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Carnicerias.Bootstrap;

internal static class CloudLabSeedCommand
{
    private static readonly JsonSerializerOptions InstallationJson = new() { WriteIndented = true };

    public static async Task<int> RunAsync(string[] args)
    {
        if (args is not ["seed-cloud-lab", var catalogPath, var installationPath])
        {
            Console.Error.WriteLine("Uso: seed-cloud-lab <catalogo.json> <archivo-privado-de-instalacion.json>");
            return 2;
        }

        try
        {
            if (!OperatingSystem.IsLinux()) throw new InvalidOperationException("Este aprovisionamiento sólo admite Linux.");
            var directory = Path.GetDirectoryName(Path.GetFullPath(installationPath))!;
            if (new DirectoryInfo(directory).LinkTarget is not null ||
                (File.GetUnixFileMode(directory) & (UnixFileMode.GroupRead | UnixFileMode.GroupWrite | UnixFileMode.GroupExecute | UnixFileMode.OtherRead | UnixFileMode.OtherWrite | UnixFileMode.OtherExecute)) != 0)
                throw new InvalidOperationException("La instalación requiere un directorio privado 0700.");
            var connectionString = ReadSecret("CARNICERIAS_CLOUD_OWNER_CONNECTION_FILE");
            var connection = new NpgsqlConnectionStringBuilder(connectionString);
            if (connection.Host != "db" || connection.Database != "carnicerias_saas_dev" ||
                connection.Port != 5432 || connection.Username != "carnicerias_saas_owner")
                throw new InvalidOperationException("Destino cloud no autorizado.");
            var adminPassword = ReadSecret("CARNICERIAS_CLOUD_ADMIN_PASSWORD_FILE");
            var cashierPassword = ReadSecret("CARNICERIAS_CLOUD_CASHIER_PASSWORD_FILE");
            if (!BootstrapPasswordPolicy.IsValid(adminPassword) || !BootstrapPasswordPolicy.IsValid(cashierPassword))
                throw new InvalidOperationException("Contraseñas cloud incompletas.");
            var catalog = CloudLabCatalog.Parse(await File.ReadAllTextAsync(catalogPath));
            catalog.Validate();

            var options = new DbContextOptionsBuilder<PlatformAccessDbContext>().UseNpgsql(connectionString).Options;
            await using var db = new PlatformAccessDbContext(options);
            await db.Database.MigrateAsync();
            await using var transaction = await db.Database.BeginTransactionAsync();
            await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(1128352846, 1112493908);");
            if (await db.Companies.AnyAsync())
            {
                if (await db.Companies.CountAsync() == 1 &&
                    await db.Companies.AnyAsync(c => c.Code == "TORITO") && File.Exists(installationPath))
                {
                    var savedInstallation = JsonNode.Parse(await File.ReadAllTextAsync(installationPath))!;
                    await CloudLabInstallation.ValidateAsync(db, savedInstallation);
                    Console.WriteLine("Torito ya está aprovisionado; no se modificaron datos ni credenciales.");
                    return 0;
                }
                throw new InvalidOperationException("La base ya contiene una instalación; no se sobrescribe.");
            }
            if (File.Exists(installationPath))
                throw new InvalidOperationException("Existe un archivo de instalación sin empresa; requiere recuperación.");

            var now = DateTimeOffset.UtcNow;
            var company = new Company("Carnicerías Torito", "TORITO");
            var center = new Branch(company.Id, "Sucursal Centro");
            var north = new Branch(company.Id, "Sucursal Norte");
            var branches = new[] { center, north };
            var hasher = new Argon2idPasswordHasher();
            var admin = UserIdentity.CreateForCompany(company.Id, "admin", "admin@torito.example.test", hasher.Hash(adminPassword));
            var adminRole = new Role("administrator", "Administrador");
            var cashierRole = new Role("cashier", "Cajero");
            var existingPermissions = await db.Permissions.ToDictionaryAsync(p => p.Code);
            var permissions = PlatformPermissionCatalog.CreateDefaultPermissions()
                .Select(p => existingPermissions.GetValueOrDefault(p.Code) ?? p).ToArray();
            db.AddRange(company, center, north, admin, adminRole, cashierRole);
            db.Permissions.AddRange(permissions.Where(p => !existingPermissions.ContainsKey(p.Code)));
            db.RolePermissions.AddRange(permissions.Select(p => new RoleCapability(adminRole.Id, p.Id)));
            // El cajero inicia con permisos mínimos; los adicionales se habilitan desde administración.
            db.UserAssignments.Add(new UserAssignment(admin.Id, adminRole.Id, company.Id));
            foreach (var (branch, username) in new[] { (center, "caja-centro"), (north, "caja-norte") })
            {
                var cashier = UserIdentity.CreateForCompany(company.Id, username, username + "@torito.example.test", hasher.Hash(cashierPassword));
                db.AddRange(cashier, new UserAssignment(cashier.Id, cashierRole.Id, company.Id, branch.Id));
            }
            db.CompanyPresentations.Add(new CompanyPresentation(company.Id, company.Name,
                "Laboratorio SaaS — datos de prueba", null, null, null, null, null, admin.Id, now));
            await db.SaveChangesAsync();

            var categoryMap = catalog.Categories.ToDictionary(c => c.Id, c =>
            {
                var category = new ProductCategory(company.Id, c.Name);
                category.SetCountPolicy(c.CountPolicy); return category;
            });
            var taxMap = catalog.Taxes.ToDictionary(t => t.Id,
                t => new TaxCatalogEntry(company.Id, t.Code, t.Name, t.Kind, t.RatePercent, admin.Id, now));
            var productMap = catalog.Products.ToDictionary(p => p.Id, p =>
            {
                var product = new CatalogProduct(company.Id, categoryMap[p.CategoryId].Id, p.Code, p.Name,
                    p.Unit, p.SaleMode, p.Cost, p.AllowSaleWithoutStock);
                product.SetScalePlu(p.ScalePlu); product.SetAnatomicalGroup(p.AnatomicalGroup);
                product.SetCountPolicyOverride(p.CountPolicyOverride); return product;
            });
            db.ProductCategories.AddRange(categoryMap.Values);
            db.TaxCatalogEntries.AddRange(taxMap.Values);
            db.CatalogProducts.AddRange(productMap.Values);
            db.ProductCodes.AddRange(catalog.Codes.Select(c => new ProductCode(company.Id, productMap[c.ProductId].Id,
                c.Code, c.Kind, c.UnitsPerPackage)));
            var list = new PriceList(company.Id, "Mostrador");
            db.PriceLists.Add(list);
            db.ProductPrices.AddRange(catalog.Prices.Select(p => new ProductPrice(company.Id, list.Id,
                productMap[p.ProductId].Id, p.Amount, now, admin.Id)));
            db.ProductTaxRules.AddRange(catalog.Rules.Select(r => new ProductTaxRule(company.Id, productMap[r.ProductId].Id,
                r.Treatment, r.RatePercent, admin.Id, now, r.TaxCatalogEntryId is Guid id ? taxMap[id].Id : null)));
            foreach (var branch in branches)
            {
                db.BranchPriceLists.Add(new BranchPriceList(company.Id, branch.Id, list.Id));
                foreach (var product in productMap.Values)
                {
                    var balance = new BranchInventoryBalance(company.Id, branch.Id, product.Id);
                    balance.SetQuantities(100, 0);
                    db.AddRange(balance, new InventoryMovement(company.Id, branch.Id, product.Id, admin.Id,
                        Guid.NewGuid(), InventoryMovementKind.OpeningBalance, 100, "Stock ficticio inicial SaaS", now));
                }
            }
            await db.SaveChangesAsync();
            var provisioning = new PosTerminalProvisioningService(db);
            var terminals = new List<object>();
            foreach (var branch in branches)
            {
                var terminal = await provisioning.CreateAsync(branch.Id, "Caja 1");
                terminals.Add(new { branchId = branch.Id, branchName = branch.Name,
                    terminalId = terminal.Terminal.Id, terminalName = terminal.Terminal.Name, credential = terminal.Credential.Token });
            }
            var tenantId = Guid.NewGuid();
            using (var sqlStream = typeof(CloudLabSeedCommand).Assembly.GetManifestResourceStream("Carnicerias.Bootstrap.CloudLabInstallation.sql")!)
            using (var sql = new StreamReader(sqlStream))
                await db.Database.ExecuteSqlRawAsync(await sql.ReadToEndAsync());
            await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO saas_control.tenant_installations (\"TenantId\",\"CompanyId\",\"Code\",\"CreatedAtUtc\") VALUES ({tenantId},{company.Id},{company.Code},{now})");
            var installation = new { tenantId, companyId = company.Id, code = company.Code,
                companyName = company.Name, terminals };
            // No hay atomicidad entre archivo y SQL. Ante fallo se conserva evidencia y se requiere recuperación explícita.
            await using (var file = new FileStream(installationPath, new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write, Share = FileShare.None, UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite }))
                await JsonSerializer.SerializeAsync(file, installation, InstallationJson);
            await transaction.CommitAsync();
            Console.WriteLine($"Torito aprovisionado: {branches.Length} sucursales, {terminals.Count} cajas, {productMap.Count} productos.");
            return 0;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            Console.Error.WriteLine("No se pudo aprovisionar Torito. No se imprimen secretos. Revisar el destino y la evidencia de instalación.");
            Console.Error.WriteLine(exception.GetType().Name);
            return 1;
        }
    }

    private static string ReadSecret(string variable)
    {
        var path = Environment.GetEnvironmentVariable(variable);
        if (string.IsNullOrWhiteSpace(path) || !Path.IsPathFullyQualified(path))
            throw new InvalidOperationException("Falta un archivo de secreto cloud.");
        return File.ReadAllText(path).Trim();
    }
}
