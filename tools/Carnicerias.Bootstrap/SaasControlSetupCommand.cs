using Carnicerias.Infrastructure;
using Npgsql;

namespace Carnicerias.Bootstrap;

internal static class SaasControlSetupCommand
{
    public static async Task<int> RunAsync()
    {
        try
        {
            if(!OperatingSystem.IsLinux())throw new InvalidOperationException("Linux required.");
            var file=Environment.GetEnvironmentVariable("CARNICERIAS_CLOUD_OWNER_CONNECTION_FILE")!;
            var passwordFile=Environment.GetEnvironmentVariable("CARNICERIAS_SAAS_OPERATOR_PASSWORD_FILE")!;
            if(!Path.IsPathFullyQualified(file)||!Path.IsPathFullyQualified(passwordFile))throw new InvalidOperationException("Private files required.");
            var text=File.ReadAllText(file).Trim();var target=new NpgsqlConnectionStringBuilder(text);
            if(target.Host!="db"||target.Port!=5432||target.Database!="carnicerias_saas_dev"||target.Username!="carnicerias_saas_owner")
                throw new InvalidOperationException("Control target mismatch.");
            var password=File.ReadAllText(passwordFile).Trim();if(!BootstrapPasswordPolicy.IsValid(password))throw new InvalidOperationException("Invalid password.");
            await using var connection=new NpgsqlConnection(text);await connection.OpenAsync();
            using var resource=typeof(SaasControlSetupCommand).Assembly.GetManifestResourceStream("Carnicerias.Bootstrap.SaasOperatorSchema.sql")!;
            using var reader=new StreamReader(resource);
            await using(var schema=new NpgsqlCommand(await reader.ReadToEndAsync(),connection))await schema.ExecuteNonQueryAsync();
            await using var insert=new NpgsqlCommand("""
                INSERT INTO saas_operator.operator_users ("Id","Username","NormalizedUsername","PasswordHash","IsActive","CreatedAtUtc")
                VALUES (@id,'superadmin','SUPERADMIN',@hash,true,@now) ON CONFLICT ("NormalizedUsername") DO NOTHING
                """,connection);
            insert.Parameters.AddWithValue("id",Guid.NewGuid());insert.Parameters.AddWithValue("hash",new Argon2idPasswordHasher().Hash(password));
            insert.Parameters.AddWithValue("now",DateTimeOffset.UtcNow);await insert.ExecuteNonQueryAsync();
            Console.WriteLine("Control SaaS y cuenta SuperAdmin disponibles; no se imprimen ni restablecen contraseñas.");return 0;
        }
        catch(Exception error)when(error is not OperationCanceledException)
        {Console.Error.WriteLine("No se pudo preparar el control SaaS: "+error.GetType().Name);return 1;}
    }
}
