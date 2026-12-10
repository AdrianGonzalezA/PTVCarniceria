using System.Security.Cryptography;
using System.Text;

namespace Carnicerias.Bootstrap;

internal static class SaasProvisioningFiles
{
    public static void PrivateDirectory(string path)
    {
        if(!OperatingSystem.IsLinux())throw new InvalidOperationException("Linux required.");
        Directory.CreateDirectory(path,UnixFileMode.UserRead|UnixFileMode.UserWrite|UnixFileMode.UserExecute);
        if(new DirectoryInfo(path).LinkTarget is not null||
            (File.GetUnixFileMode(path)&(UnixFileMode.GroupRead|UnixFileMode.GroupWrite|UnixFileMode.GroupExecute|UnixFileMode.OtherRead|UnixFileMode.OtherWrite|UnixFileMode.OtherExecute))!=0)
            throw new InvalidOperationException("Private directory required.");
    }
    public static string Password(string path)
    {
        if(!File.Exists(path))WriteOnce(path,Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+','-').Replace('/','_'));
        if(new FileInfo(path).LinkTarget is not null)throw new InvalidOperationException("Unexpected secret link.");
        var value=File.ReadAllText(path).Trim();
        if(value.Length!=43||value.Any(c=>!char.IsAsciiLetterOrDigit(c)&&c is not '-' and not '_'))throw new InvalidOperationException("Invalid provisioning secret.");
        return value;
    }
    public static void WriteOnce(string path,string content)
    {
        if(!OperatingSystem.IsLinux())throw new InvalidOperationException("Linux required.");
        if(new FileInfo(path).LinkTarget is not null)throw new InvalidOperationException("Unexpected file link.");
        if(File.Exists(path))
        {
            if(File.ReadAllText(path)!=content)throw new InvalidOperationException("Provisioning material differs; recovery required.");
            return;
        }
        var temporary=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        try
        {
            using(var file=new FileStream(temporary,new FileStreamOptions{Mode=FileMode.CreateNew,Access=FileAccess.Write,Share=FileShare.None,
                UnixCreateMode=UnixFileMode.UserRead|UnixFileMode.UserWrite}))
            {var bytes=Encoding.UTF8.GetBytes(content);try{file.Write(bytes);file.Flush(true);}finally{CryptographicOperations.ZeroMemory(bytes);}}
            File.SetUnixFileMode(temporary,UnixFileMode.UserRead);File.Move(temporary,path);
        }
        finally{if(File.Exists(temporary))File.Delete(temporary);}
    }
    // PostgreSQL SCRAM verifier: DDL never includes the clear database password.
    public static string ScramVerifier(string password)
    {
        var salt=RandomNumberGenerator.GetBytes(16);
        var salted=Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(password),salt,4096,HashAlgorithmName.SHA256,32);
        var client=HMACSHA256.HashData(salted,"Client Key"u8);var stored=SHA256.HashData(client);
        var server=HMACSHA256.HashData(salted,"Server Key"u8);
        try{return "SCRAM-SHA-256$4096:"+Convert.ToBase64String(salt)+"$"+Convert.ToBase64String(stored)+":"+Convert.ToBase64String(server);}
        finally{CryptographicOperations.ZeroMemory(salted);CryptographicOperations.ZeroMemory(client);CryptographicOperations.ZeroMemory(stored);CryptographicOperations.ZeroMemory(server);}
    }
}
