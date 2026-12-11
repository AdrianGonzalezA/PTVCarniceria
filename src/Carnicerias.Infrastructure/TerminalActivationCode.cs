using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
namespace Carnicerias.Infrastructure;
public sealed record TerminalActivationCode(string Value,string Hash)
{
 public override string ToString()=>nameof(TerminalActivationCode);
 public static TerminalActivationCode Issue(string code)
 {var value=code+"."+Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+','-').Replace('/','_');Company(value);return new(value,ComputeHash(value));}
 public static string Company(string value)
 {if(value is null||!Regex.IsMatch(value,@"^[A-Z0-9][A-Z0-9-]{0,38}[A-Z0-9]\.[A-Za-z0-9_-]{43}$",RegexOptions.CultureInvariant))throw new ArgumentException("Invalid activation code.");return value.Split('.')[0];}
 public static string ComputeHash(string value)=>Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
 public static bool CanReplay(Guid original,string proof,DateTimeOffset claimed,Guid installation,string submitted,DateTimeOffset now)=>
 original==installation&&proof==submitted&&now>=claimed&&now<claimed.AddHours(24);
}
