using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
namespace Carnicerias.Infrastructure;
public static class PosTerminalLifecycle
{
 public static async Task LockAsync(PlatformAccessDbContext db,Guid terminalId,CancellationToken ct)
 {
  await using var command=new NpgsqlCommand("SELECT pg_advisory_xact_lock(1128352847,hashtext(@terminal))",(NpgsqlConnection)db.Database.GetDbConnection(),(NpgsqlTransaction)db.Database.CurrentTransaction!.GetDbTransaction());
  command.Parameters.AddWithValue("terminal",terminalId.ToString());await command.ExecuteNonQueryAsync(ct);
  command.CommandText="""SELECT "Id" FROM platform_access.pos_terminals WHERE "Id"=@id FOR UPDATE""";command.Parameters.Clear();command.Parameters.AddWithValue("id",terminalId);await command.ExecuteScalarAsync(ct);
 }
}
