using System.Net.Mail;
namespace Carnicerias.Infrastructure;
public sealed record ReceiptContactDetails(string? Email,string? Phone,bool EmailCopyRequested)
{
 public static ReceiptContactDetails Create(string? email,string? phone,bool requested)
 {
  var e=string.IsNullOrWhiteSpace(email)?null:email.Trim();var p=string.IsNullOrWhiteSpace(phone)?null:phone.Trim();
  if(e?.Length>254||p?.Length>40||e?.Any(char.IsControl)==true||p?.Any(char.IsControl)==true||
   e is not null&&(!MailAddress.TryCreate(e,out var parsed)||parsed.Address!=e)||requested&&e is null)
    throw new ArgumentException("Invalid receipt contact.");
  return new(e,p,requested);
 }
}
