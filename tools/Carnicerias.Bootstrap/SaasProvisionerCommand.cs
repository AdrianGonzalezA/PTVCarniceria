using System.Buffers.Binary;
using System.Runtime.InteropServices;
using Carnicerias.Infrastructure;
using Npgsql;

namespace Carnicerias.Bootstrap;

internal static partial class SaasProvisionerCommand
{
    public static async Task<int> RunAsync(bool once)
    {
        if(!OperatingSystem.IsLinux()){Console.Error.WriteLine("Linux required.");return 1;}
        try
        {
            var file=Environment.GetEnvironmentVariable("CARNICERIAS_SAAS_PROVISIONER_CONNECTION_FILE")!;
            if(!Path.IsPathFullyQualified(file))throw new InvalidOperationException("Private connection file required.");
            var text=File.ReadAllText(file).Trim();var parsed=new NpgsqlConnectionStringBuilder(text);
            if(parsed.Host!="db"||parsed.Port!=5432||parsed.Database!="carnicerias_saas_dev"||parsed.Username!="carnicerias_saas_provisioner")
                throw new InvalidOperationException("Provisioner target mismatch.");
            foreach(var root in new[]{"/provisioning","/resources","/tenant-keys"})SaasProvisioningFiles.PrivateDirectory(root);
            using var stop=new CancellationTokenSource();
            using var signal=PosixSignalRegistration.Create(PosixSignal.SIGTERM,context=>{context.Cancel=true;stop.Cancel();});
            var store=new SaasControlStore(text);
            do
            {
                var pending = await store.PendingJobsAsync(stop.Token);
                await File.WriteAllTextAsync("/tmp/saas-provisioner-heartbeat", DateTimeOffset.UtcNow.ToString("O"), stop.Token);
                foreach(var id in pending)
                {
                    await using var cluster=new NpgsqlConnection(text);await cluster.OpenAsync(stop.Token);
                    var key=BinaryPrimitives.ReadInt32LittleEndian(id.ToByteArray());
                    await using var acquire=new NpgsqlCommand("SELECT pg_try_advisory_lock(1128352846,@key)",cluster);
                    acquire.Parameters.AddWithValue("key",key);
                    if(!(bool)(await acquire.ExecuteScalarAsync(stop.Token))!)continue;
                    try
                    {
                        var job=await store.GetJobAsync(id,stop.Token);
                        if(job is null||job.Status is not ("pending" or "provisioning"))continue;
                        await store.SetJobStateAsync(id,"provisioning",ct:stop.Token);
                        try
                        {
                            await ExecuteJobAsync(cluster,text,job.Specification,stop.Token);
                            await store.SetJobStateAsync(id,"ready",ct:stop.Token);
                            Console.WriteLine("Empresa "+job.Specification.Code+": lista.");
                        }
                        catch(Exception error)when(error is not OperationCanceledException)
                        {
                            var code=error is PostgresException pg?"PG_"+pg.SqlState:
                                error is InvalidOperationException{Message:"LAB_AFTER_DATABASE"}?"LAB_AFTER_DATABASE":"PROVISIONING_FAILED";
                            await store.SetJobStateAsync(id,"failed",code,stop.Token);
                            Console.Error.WriteLine("Alta "+job.Specification.Code+": "+code+" ("+error.GetType().Name+"). Se conservan recursos.");
                        }
                    }
                    finally
                    {
                        if(cluster.State==System.Data.ConnectionState.Open)
                        {await using var unlock=new NpgsqlCommand("SELECT pg_advisory_unlock(1128352846,@key)",cluster);unlock.Parameters.AddWithValue("key",key);await unlock.ExecuteScalarAsync(CancellationToken.None);}
                    }
                }
                if(!once)await Task.Delay(TimeSpan.FromSeconds(2),stop.Token);
            }while(!once&&!stop.IsCancellationRequested);
            return 0;
        }
        catch(OperationCanceledException){return 0;}
        catch(Exception error){Console.Error.WriteLine("Aprovisionador detenido: "+error.GetType().Name);return 1;}
    }
}
