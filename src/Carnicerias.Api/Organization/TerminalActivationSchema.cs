using Carnicerias.Infrastructure;
using Microsoft.EntityFrameworkCore;
namespace Carnicerias.Api.Organization;
public static class TerminalActivationSchema
{
 public static Task<bool> ReadyAsync(PlatformAccessDbContext db,CancellationToken ct)=>db.Database.SqlQueryRaw<bool>("""
 SELECT count(*)=14 AS "Value" FROM information_schema.columns WHERE table_schema='platform_access' AND table_name='terminal_activations'
 """).SingleAsync(ct);
}
