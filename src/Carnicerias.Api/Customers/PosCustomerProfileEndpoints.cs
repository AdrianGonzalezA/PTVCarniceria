using System.Data;
using Carnicerias.Api.Security;
using Carnicerias.Infrastructure;
using Carnicerias.PlatformAccess;
using Microsoft.EntityFrameworkCore;
using Npgsql;
namespace Carnicerias.Api.Customers;

public static class PosCustomerProfileEndpoints
{
 public static IEndpointRouteBuilder MapPosCustomerProfileEndpoints(this IEndpointRouteBuilder app)
 {
  app.MapPost("/api/customers/fiscal-profile",SaveAsync).RequireOperationalContext();return app;
 }
 private static IResult Error(int status,string code)=>Results.Json(new {error=new {code,message="No se pudo guardar la ficha del cliente"}},statusCode:status);
 private static async Task<IResult> SaveAsync(ProfileRequest request,PlatformAccessDbContext db,OperationalContextAccessor accessor,HttpContext http,CancellationToken ct)
 {
  var origin=http.Request.Headers.Origin.ToString();
  if(!string.IsNullOrEmpty(origin)&&!RequestOriginValidator.IsAllowed(origin,http.Request))return Error(403,"CSRF_REJECTED");
  if(request.CustomerId==Guid.Empty||request.Name?.Length>200||request.EmailCopyRequested&&string.IsNullOrWhiteSpace(request.Email))return Error(400,"CUSTOMER_PROFILE_INVALID");
  var status=request.FiscalTaxStatus switch {"registered"=>SaleRecipientTaxStatus.Registered,"smallTaxpayer"=>SaleRecipientTaxStatus.SmallTaxpayer,"exempt"=>SaleRecipientTaxStatus.Exempt,"finalConsumer"=>SaleRecipientTaxStatus.FinalConsumer,_=>(SaleRecipientTaxStatus?)null};
  if(status is null)return Error(400,"CUSTOMER_PROFILE_INVALID");
  var name=string.IsNullOrWhiteSpace(request.Name)&&status==SaleRecipientTaxStatus.FinalConsumer?"A CONSUMIDOR FINAL":request.Name;
  try{
   var validated=new CustomerAccount(accessor.Context.CompanyId,"VALIDATION",name!);
   validated.UpdateFiscalProfile(status,request.DocumentNumber,request.Address,request.Locality,request.Province);
   validated.UpdateContact(request.Email,request.Phone);validated.UpdateFiscalIdentity(request.DocumentType,request.PostalCode);
   await using var transaction=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable,ct);
   CustomerAccount? customer=null;
   if(request.CustomerId is Guid id){customer=await db.CustomerAccounts.SingleOrDefaultAsync(c=>c.CompanyId==accessor.Context.CompanyId&&c.Id==id&&c.IsActive,ct);if(customer is null)return Error(404,"CUSTOMER_NOT_FOUND");
    if(customer.ProfileUpdatedAtUtc!=request.ExpectedUpdatedAtUtc)return Error(409,"CUSTOMER_CHANGED");}
   if(validated.FiscalDocumentNumber is {Length:>0} document){var matches=await db.CustomerAccounts.Where(c=>c.CompanyId==accessor.Context.CompanyId&&c.IsActive&&c.FiscalDocumentNumber==document).Take(2).ToArrayAsync(ct);
    if(matches.Length>1||customer is not null&&matches.Any(c=>c.Id!=customer.Id))return Error(409,"CUSTOMER_DOCUMENT_EXISTS");
    customer??=matches.SingleOrDefault();}
   if(customer is null){customer=new CustomerAccount(accessor.Context.CompanyId,"C-"+Guid.NewGuid().ToString("N"),name!);db.CustomerAccounts.Add(customer);}
   customer.UpdateDetails(customer.Code,name!);customer.UpdateFiscalProfile(status,request.DocumentNumber,request.Address,request.Locality,request.Province);
   customer.UpdateContact(request.Email,request.Phone);customer.UpdateFiscalIdentity(request.DocumentType,request.PostalCode);
   await db.SaveChangesAsync(ct);await transaction.CommitAsync(ct);http.Response.Headers.CacheControl="no-store";
   return Results.Ok(new {customer.Id,customer.Code,customer.Name,fiscalTaxStatus=request.FiscalTaxStatus,
    fiscalDocumentNumber=customer.FiscalDocumentNumber,fiscalAddress=customer.FiscalAddress,fiscalLocality=customer.FiscalLocality,
    fiscalProvince=customer.FiscalProvince,customer.Email,customer.Phone,fiscalDocumentType=customer.FiscalDocumentType,
    fiscalPostalCode=customer.FiscalPostalCode,customer.ProfileUpdatedAtUtc,customer.ArcaUpdatedAtUtc});
  }catch(ArgumentException){return Error(400,"CUSTOMER_PROFILE_INVALID");}
  catch(DbUpdateConcurrencyException){return Error(409,"CUSTOMER_CHANGED");}
  catch(DbUpdateException e)when(e.InnerException is PostgresException {SqlState:"23505" or "40001" or "40P01"}){return Error(409,"CUSTOMER_CHANGED");}
  catch(PostgresException e)when(e.SqlState is "40001" or "40P01"){return Error(409,"CUSTOMER_CHANGED");}
 }
 public sealed record ProfileRequest(Guid? CustomerId,string? Name,string FiscalTaxStatus,string? DocumentNumber,
  string? Address,string? Locality,string? Province,string? Email,string? Phone,string? DocumentType=null,
  string? PostalCode=null,DateTimeOffset? ExpectedUpdatedAtUtc=null,bool EmailCopyRequested=false);
}
