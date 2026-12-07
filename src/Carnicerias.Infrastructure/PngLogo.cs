using System.Buffers.Binary;
using System.IO.Compression;
namespace Carnicerias.Infrastructure;

public static class PngLogo
{
    public const int MaximumBytes = 1024 * 1024;
    public const int MaximumDimension = 2048;
    private const string Prefix = "data:image/png;base64,";
    public static string? Validate(string? value)
    {
        if (value is null) return null;
        if (!value.StartsWith(Prefix,StringComparison.Ordinal) || value.Length > Prefix.Length + ((MaximumBytes+2)/3)*4)
            throw new ArgumentException("Logo must be a PNG of up to 1 MiB.");
        try
        {
            var bytes=Convert.FromBase64String(value[Prefix.Length..]);
            ValidateBytes(bytes);
            return Prefix+Convert.ToBase64String(bytes);
        }
        catch (Exception e) when (e is FormatException or InvalidDataException or IOException or OverflowException)
        { throw new ArgumentException("Invalid PNG logo.",e); }
    }
    private static void ValidateBytes(byte[] bytes)
    {
        if (bytes.Length is < 45 or > MaximumBytes || !bytes.AsSpan(0,8).SequenceEqual(new byte[]{137,80,78,71,13,10,26,10}))
            throw new ArgumentException("Invalid PNG signature.");
        var width=BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(16,4));
        var height=BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(20,4));
        if (width is 0 or > MaximumDimension || height is 0 or > MaximumDimension)
            throw new ArgumentException("PNG dimensions must be between 1 and 2048 pixels.");
        var channels=bytes[25] switch {0=>1,2=>3,3=>1,4=>2,6=>4,_=>0};
        if (bytes[24]!=8 || channels==0 || bytes[26]!=0 || bytes[27]!=0 || bytes[28]!=0)
            throw new ArgumentException("Use a standard non-interlaced 8-bit PNG.");
        var offset=8; var ended=false; var first=true;
        using var compressed=new MemoryStream();
        while(offset<=bytes.Length-12)
        {
            var length=checked((int)BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(offset,4)));
            if(length>bytes.Length-offset-12) throw new ArgumentException("Truncated PNG.");
            var kind=System.Text.Encoding.ASCII.GetString(bytes,offset+4,4);
            if(first && (kind!="IHDR" || length!=13) || !first && kind=="IHDR" || kind=="acTL")
                throw new ArgumentException("Invalid or animated PNG.");
            first=false;
            uint crc=0xffffffff;
            foreach(var b in bytes.AsSpan(offset+4,length+4))
            { crc^=b; for(var bit=0;bit<8;bit++) crc=(crc&1)!=0 ? (crc>>1)^0xedb88320 : crc>>1; }
            if((crc^0xffffffff)!=BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(offset+8+length,4)))
                throw new ArgumentException("Corrupt PNG checksum.");
            if(kind=="IDAT") compressed.Write(bytes,offset+8,length);
            offset+=length+12;
            if(kind=="IEND") { if(length!=0 || offset!=bytes.Length) throw new ArgumentException("Invalid PNG end."); ended=true; break; }
        }
        if(!ended || compressed.Length==0) throw new ArgumentException("Incomplete PNG.");
        compressed.Position=0;
        using var decoded=new ZLibStream(compressed,CompressionMode.Decompress);
        var stride=checked((int)width*channels+1); var expected=checked(stride*(int)height);
        var buffer=new byte[4096]; var total=0; int read;
        while((read=decoded.Read(buffer))>0)
        {
            if(read>expected-total) throw new ArgumentException("Invalid PNG pixel size.");
            for(var i=0;i<read;i++) if((total+i)%stride==0 && buffer[i]>4) throw new ArgumentException("Invalid PNG filter.");
            total+=read;
        }
        if(total!=expected) throw new ArgumentException("Incomplete PNG pixels.");
    }
}
