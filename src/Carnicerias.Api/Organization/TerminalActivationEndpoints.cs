using Carnicerias.Api.Cloud;
using Carnicerias.Infrastructure;
using Carnicerias.PlatformAccess;
using Carnicerias.Api.Security;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
namespace Carnicerias.Api.Organization;
public static partial class AdminTerminalEndpoints
{
 public static void MapTerminalActivationEndpoints(this IEndpointRouteBuilder app)
 {
  app.MapPost("/api/admin/companies/{companyId:guid}/branches/{branchId:guid}/terminals/{terminalId:guid}/activation",IssueActivationAsync)
   .RequireOperationalPermission(PlatformPermissionCatalog.OrganizationManage);
  app.MapPost("/api/terminal-activations/claim",ClaimActivationAsync).RequireRateLimiting("terminal-activation");
 }
 private static NpgsqlCommand Command(PlatformAccessDbContext db,string sql,params (string,object?)[] values)
 {
  var cmd=new NpgsqlCommand(sql,(NpgsqlConnection)db.Database.GetDbConnection(),(NpgsqlTransaction)db.Database.CurrentTransaction!.GetDbTransaction());
  foreach(var (key,value) in values)cmd.Parameters.AddWithValue(key,value??DBNull.Value);return cmd;
 }
 private static async Task<IResult> IssueActivationAsync(Guid companyId,Guid branchId,Guid terminalId,PlatformAccessDbContext db,
 OperationalContextAccessor accessor,CloudTenantRequestContext tenant,HttpContext http,TimeProvider clock,CancellationToken ct)
 {
  if(!AllowedOrigin(http))return Error(403,"CSRF_REJECTED");
  if(!await TerminalActivationSchema.ReadyAsync(db,ct))return Error(503,"ACTIVATION_NOT_READY");
  if(tenant.Tenant.CompanyId!=companyId||!await IsAuthorizedBranchAsync(db,accessor.Context.UserId,companyId,branchId,ct))return Error(404,"BRANCH_NOT_FOUND");
  if(!await db.UserAssignments.AnyAsync(a=>a.UserId==accessor.Context.UserId&&a.CompanyId==companyId&&a.BranchId==null&&db.Roles.Any(r=>r.Id==a.RoleId&&r.Code=="administrator"),ct))return Error(403,"COMPANY_ADMIN_REQUIRED");
  await using var tx=await db.Database.BeginTransactionAsync(ct);await PosTerminalLifecycle.LockAsync(db,terminalId,ct);
  var terminal=await db.PosTerminals.AsNoTracking().SingleOrDefaultAsync(t=>t.Id==terminalId&&t.CompanyId==companyId&&t.BranchId==branchId,ct);
  if(terminal is null||!terminal.IsActive||terminal.IsHistorical||terminal.CredentialHash is null||!await IsActiveBranchAsync(db,companyId,branchId,ct))return Error(409,"TERMINAL_NOT_ACTIVE");
  if(await HasOpenOperationsAsync(db,companyId,branchId,terminalId,ct))return Error(409,"TERMINAL_HAS_OPEN_OPERATIONS");
  var code=TerminalActivationCode.Issue(tenant.Tenant.Code);var now=clock.GetUtcNow();var expires=now.AddMinutes(30);
  await using var revoke=Command(db,"UPDATE platform_access.terminal_activations SET revoked_at=@now WHERE terminal_id=@terminal AND claimed_at IS NULL AND revoked_at IS NULL",("now",now),("terminal",terminalId));await revoke.ExecuteNonQueryAsync(ct);
  await using var insert=Command(db,"""
   INSERT INTO platform_access.terminal_activations(code_hash,company_id,branch_id,terminal_id,expected_hash,created_by,created_at,expires_at)
   VALUES(@hash,@company,@branch,@terminal,@expected,@user,@now,@expires)
   """,("hash",code.Hash),("company",companyId),("branch",branchId),("terminal",terminalId),("expected",terminal.CredentialHash),("user",accessor.Context.UserId),("now",now),("expires",expires));await insert.ExecuteNonQueryAsync(ct);
  await tx.CommitAsync(ct);http.Response.Headers.CacheControl="no-store";return Results.Ok(new {code=code.Value,expiresAtUtc=expires});
 }
 private sealed record ActivationClaim(string Code,Guid InstallationId,string InstallationSecret) { public override string ToString()=>nameof(ActivationClaim); }
 private sealed record ActivationRow(Guid Company,Guid Branch,Guid Terminal,string Expected,DateTimeOffset Expires,DateTimeOffset? Revoked,
 Guid? Installation,string? Proof,DateTimeOffset? Claimed,string? ProtectedCredential,string? CredentialHash);
 private static async Task<IResult> ClaimActivationAsync(ActivationClaim request,PlatformAccessDbContext db,CloudTenantRequestContext tenant,
 IDataProtectionProvider protection,HttpContext http,TimeProvider clock,CancellationToken ct)
 {
  http.Response.Headers.CacheControl="no-store";
  if(!AllowedOrigin(http)||!http.Request.IsHttps||http.Request.PathBase!="/tenants/"+tenant.Tenant.Code)return Error(403,"ACTIVATION_ORIGIN_INVALID");
  string codeCompany;
  try{codeCompany=TerminalActivationCode.Company(request.Code);}catch(ArgumentException){return Error(400,"ACTIVATION_INVALID");}
  if(codeCompany!=tenant.Tenant.Code||request.InstallationId==Guid.Empty||request.InstallationSecret is null||!System.Text.RegularExpressions.Regex.IsMatch(request.InstallationSecret,@"^[A-Za-z0-9_-]{43}$"))return Error(400,"ACTIVATION_INVALID");
  if(!await TerminalActivationSchema.ReadyAsync(db,ct))return Error(503,"ACTIVATION_NOT_READY");
  var hash=TerminalActivationCode.ComputeHash(request.Code);var proof=TerminalActivationCode.ComputeHash(request.InstallationSecret);
  await using var tx=await db.Database.BeginTransactionAsync(ct);
  Guid terminalId;
  await using(var lookup=Command(db,"SELECT terminal_id FROM platform_access.terminal_activations WHERE code_hash=@hash",("hash",hash)))
  {var value=await lookup.ExecuteScalarAsync(ct);if(value is not Guid id)return Error(409,"ACTIVATION_UNAVAILABLE");terminalId=id;}
  await PosTerminalLifecycle.LockAsync(db,terminalId,ct);
  var now=clock.GetUtcNow();
  ActivationRow row;
  await using(var cmd=Command(db,"SELECT company_id,branch_id,terminal_id,expected_hash,expires_at,revoked_at,installation_id,proof_hash,claimed_at,protected_credential,credential_hash FROM platform_access.terminal_activations WHERE code_hash=@hash FOR UPDATE",("hash",hash)))
  await using(var r=await cmd.ExecuteReaderAsync(ct))
  {
   if(!await r.ReadAsync(ct))return Error(409,"ACTIVATION_UNAVAILABLE");
   row=new(r.GetGuid(0),r.GetGuid(1),r.GetGuid(2),r.GetString(3),r.GetFieldValue<DateTimeOffset>(4),r.IsDBNull(5)?null:r.GetFieldValue<DateTimeOffset>(5),r.IsDBNull(6)?null:r.GetGuid(6),r.IsDBNull(7)?null:r.GetString(7),r.IsDBNull(8)?null:r.GetFieldValue<DateTimeOffset>(8),r.IsDBNull(9)?null:r.GetString(9),r.IsDBNull(10)?null:r.GetString(10));
  }
  if(row.Company!=tenant.Tenant.CompanyId||row.Revoked is not null)return Error(409,"ACTIVATION_UNAVAILABLE");
  var terminal=await db.PosTerminals.SingleOrDefaultAsync(t=>t.Id==row.Terminal&&t.CompanyId==row.Company&&t.BranchId==row.Branch,ct);
  if(terminal is null||!terminal.IsActive||terminal.IsHistorical||!await IsActiveBranchAsync(db,row.Company,row.Branch,ct))return Error(409,"ACTIVATION_UNAVAILABLE");
  var protector=protection.CreateProtector("Carnicerias.TerminalActivation.v1",tenant.Tenant.TenantId.ToString(),terminal.Id.ToString());string credential;
  if(row.Claimed is { } claimed)
  {
   if(!TerminalActivationCode.CanReplay(row.Installation!.Value,row.Proof!,claimed,request.InstallationId,proof,now)||terminal.CredentialHash!=row.CredentialHash)return Error(409,"ACTIVATION_ALREADY_USED");
   credential=protector.Unprotect(row.ProtectedCredential!);
  }
  else
  {
   if(now>=row.Expires||terminal.CredentialHash!=row.Expected)return Error(409,"ACTIVATION_UNAVAILABLE");
   if(await HasOpenOperationsAsync(db,row.Company,row.Branch,terminal.Id,ct))return Error(409,"TERMINAL_HAS_OPEN_OPERATIONS");
   var issued=PosTerminalCredential.Issue();credential=issued.Token;terminal.AssignCredentialHash(issued.Hash);
   await RevokeSessionsAsync(db,terminal.Id,now,ct);await db.SaveChangesAsync(ct);
   await using var update=Command(db,"UPDATE platform_access.terminal_activations SET installation_id=@installation,proof_hash=@proof,claimed_at=@now,protected_credential=@protected,credential_hash=@credential WHERE code_hash=@hash",("installation",request.InstallationId),("proof",proof),("now",now),("protected",protector.Protect(credential)),("credential",issued.Hash),("hash",hash));await update.ExecuteNonQueryAsync(ct);
  }
  var companyName=await db.Companies.Where(c=>c.Id==row.Company).Select(c=>c.Name).SingleAsync(ct);
  var branchName=await db.Branches.Where(b=>b.Id==row.Branch).Select(b=>b.Name).SingleAsync(ct);
  await tx.CommitAsync(ct);
  return Results.Ok(new {companyCode=tenant.Tenant.Code,companyId=row.Company,branchId=row.Branch,terminalId=row.Terminal,companyName,branchName,terminalName=terminal.Name,credential});
 }
}
