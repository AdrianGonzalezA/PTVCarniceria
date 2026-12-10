using Carnicerias.PlatformAccess;
using Npgsql;

namespace Carnicerias.Bootstrap;

internal static class SaasTenantDatabase
{
    public static async Task<string> EnsureAsync(NpgsqlConnection cluster,SaasTenantSpecification spec,string ownerPassword,string runtimePassword,CancellationToken ct)
    {
        var names=SaasTenantResourceNames.For(spec.TenantId);var marker="carnicerias-saas:"+spec.TenantId;
        await RoleAsync(cluster,names.OwnerRole,ownerPassword,marker,ct);
        await RoleAsync(cluster,names.RuntimeRole,runtimePassword,marker,ct);
        await ExecuteAsync(cluster,"GRANT "+Quote(names.OwnerRole)+" TO carnicerias_saas_provisioner WITH SET TRUE, INHERIT FALSE",ct);
        string? owner=null;string? savedMarker=null;
        await using(var query=new NpgsqlCommand("SELECT pg_get_userbyid(datdba),shobj_description(oid,'pg_database') FROM pg_database WHERE datname=@name",cluster))
        {
            query.Parameters.AddWithValue("name",names.Database);await using var reader=await query.ExecuteReaderAsync(ct);
            if(await reader.ReadAsync(ct)){owner=reader.GetString(0);savedMarker=reader.IsDBNull(1)?null:reader.GetString(1);}
        }
        if(owner is null)
            await ExecuteAsync(cluster,"CREATE DATABASE "+Quote(names.Database)+" OWNER "+Quote(names.OwnerRole)+" TEMPLATE template0 ALLOW_CONNECTIONS false",ct);
        else if(owner!=names.OwnerRole||savedMarker is not null&&savedMarker!=marker)
            throw new InvalidOperationException("DATABASE_OWNERSHIP_CONFLICT");
        var ownerConnection=new NpgsqlConnectionStringBuilder{Host="db",Port=5432,Database=names.Database,Username=names.OwnerRole,
            Password=ownerPassword,MaxPoolSize=5,Timeout=15,CommandTimeout=120}.ConnectionString;
        if(Environment.GetEnvironmentVariable("CARNICERIAS_SAAS_LAB_HALT_AFTER_DATABASE")==spec.RequestId.ToString())
            throw new InvalidOperationException("LAB_AFTER_DATABASE");
        // The database is born closed. Publish a private ACL before permitting its first connection.
        await ExecuteAsync(cluster,"SET ROLE "+Quote(names.OwnerRole),ct);
        try
        {
            await ExecuteAsync(cluster,"REVOKE ALL ON DATABASE "+Quote(names.Database)+" FROM PUBLIC; GRANT CONNECT ON DATABASE "+Quote(names.Database)+
                " TO "+Quote(names.OwnerRole)+","+Quote(names.RuntimeRole)+"; ALTER DATABASE "+Quote(names.Database)+" ALLOW_CONNECTIONS true",ct);
        }
        finally{await ExecuteAsync(cluster,"RESET ROLE",CancellationToken.None);}
        await using var database=new NpgsqlConnection(ownerConnection);await database.OpenAsync(ct);
        if(savedMarker is null)
        {
            await using var empty=new NpgsqlCommand("""
                SELECT (SELECT count(*) FROM pg_namespace WHERE nspname NOT IN ('public','pg_catalog','information_schema') AND left(nspname,3)<>'pg_')
                    +(SELECT count(*) FROM pg_class c JOIN pg_namespace n ON n.oid=c.relnamespace WHERE n.nspname='public')
                    +(SELECT count(*) FROM pg_proc p JOIN pg_namespace n ON n.oid=p.pronamespace WHERE n.nspname='public')
                    +(SELECT count(*) FROM pg_type t JOIN pg_namespace n ON n.oid=t.typnamespace WHERE n.nspname='public')
                    +(SELECT count(*) FROM pg_extension WHERE extname<>'plpgsql')
                """,database);
            if((long)(await empty.ExecuteScalarAsync(ct))! !=0)throw new InvalidOperationException("UNMARKED_DATABASE_NOT_EMPTY");
            await ExecuteAsync(database,"COMMENT ON DATABASE "+Quote(names.Database)+" IS '"+marker+"'",ct);
        }
        await ExecuteAsync(database,"REVOKE CONNECT ON DATABASE "+Quote(names.Database)+" FROM PUBLIC; GRANT CONNECT ON DATABASE "+Quote(names.Database)+" TO "+Quote(names.RuntimeRole),ct);
        return ownerConnection;
    }
    private static async Task RoleAsync(NpgsqlConnection connection,string name,string password,string marker,CancellationToken ct)
    {
        var exists=false;string? saved=null;
        await using(var query=new NpgsqlCommand("""
            SELECT rolcanlogin,rolsuper,rolcreatedb,rolcreaterole,rolreplication,rolbypassrls,shobj_description(oid,'pg_authid')
            FROM pg_roles WHERE rolname=@name
            """,connection))
        {
            query.Parameters.AddWithValue("name",name);await using var reader=await query.ExecuteReaderAsync(ct);
            if(await reader.ReadAsync(ct))
            {
                exists=true;if(!reader.GetBoolean(0)||Enumerable.Range(1,5).Any(reader.GetBoolean))throw new InvalidOperationException("ROLE_PRIVILEGE_CONFLICT");
                saved=reader.IsDBNull(6)?null:reader.GetString(6);
            }
        }
        if(!exists)
        {
            var verifier=SaasProvisioningFiles.ScramVerifier(password);
            await using var transaction=await connection.BeginTransactionAsync(ct);
            await using var create=new NpgsqlCommand("CREATE ROLE "+Quote(name)+" LOGIN NOSUPERUSER NOCREATEDB NOCREATEROLE NOREPLICATION NOBYPASSRLS CONNECTION LIMIT 30 PASSWORD '"+verifier+"'; COMMENT ON ROLE "+Quote(name)+" IS '"+marker+"'",connection,transaction);
            await create.ExecuteNonQueryAsync(ct);await transaction.CommitAsync(ct);saved=marker;
        }
        if(saved!=marker)throw new InvalidOperationException("ROLE_OWNERSHIP_CONFLICT");
        await using(var memberships=new NpgsqlCommand("SELECT EXISTS(SELECT 1 FROM pg_auth_members m JOIN pg_roles r ON r.oid=m.member WHERE r.rolname=@name)",connection))
        {
            memberships.Parameters.AddWithValue("name",name);
            if((bool)(await memberships.ExecuteScalarAsync(ct))!)throw new InvalidOperationException("ROLE_MEMBERSHIP_CONFLICT");
        }
        await using(var admin=new NpgsqlCommand("""
            SELECT EXISTS(SELECT 1 FROM pg_auth_members m JOIN pg_roles r ON r.oid=m.roleid
                JOIN pg_roles u ON u.oid=m.member WHERE r.rolname=@name AND u.rolname=current_user AND m.admin_option)
            """,connection))
        {
            admin.Parameters.AddWithValue("name",name);
            if(!(bool)(await admin.ExecuteScalarAsync(ct))!)throw new InvalidOperationException("ROLE_CREATOR_CONFLICT");
        }
    }
    internal static string Quote(string name)
    {
        if(name.Length>63||name.Any(c=>!char.IsAsciiLetterOrDigit(c)&&c!='_'))throw new ArgumentException("Invalid generated SQL identifier.",nameof(name));
        return "\""+name+"\"";
    }
    internal static async Task ExecuteAsync(NpgsqlConnection connection,string sql,CancellationToken ct)
    {await using var command=new NpgsqlCommand(sql,connection);command.CommandTimeout=120;await command.ExecuteNonQueryAsync(ct);}
}
