using Carnicerias.Infrastructure;
namespace Carnicerias.ArchitectureTests;
public sealed class CompanyPresentationTests
{
    private const string Png = "data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAAAIAAAABCAYAAAD0In+KAAAADklEQVR4AWMAgv8MQAAABQQBAEWTFSEAAAAASUVORK5CYII=";
    [Fact] public void KeepsIndependentCompanyLogosAndAuditActor()
    {
        var company=Guid.NewGuid(); var actor=Guid.NewGuid(); var now=DateTimeOffset.UtcNow;
        var p=new CompanyPresentation(company," La Rústica "," Córdoba ","351 123","local@example.com","https://example.com",Png,null,actor,now);
        Assert.Equal(company,p.CompanyId); Assert.Equal("La Rústica",p.DisplayName);
        Assert.Equal("Córdoba",p.Address); Assert.Equal(Png,p.ScreenLogoDataUrl); Assert.Null(p.PrintLogoDataUrl);
        p.Update("La Rústica",null,null,null,null,null,Png,actor,now.AddMinutes(1));
        Assert.Null(p.ScreenLogoDataUrl); Assert.Equal(Png,p.PrintLogoDataUrl); Assert.Equal(actor,p.UpdatedByUserId);
    }
    [Fact] public void RejectsRemoteImagesSvgTruncatedAndCorruptPng()
    {
        Assert.Equal(Png,PngLogo.Validate(Png)); Assert.Null(PngLogo.Validate(null));
        foreach(var bad in new[]{"https://example.com/logo.png","data:image/svg+xml;base64,PHN2Zz4=","data:image/png;base64,bm90LXBuZw==",Png[..^8]})
            Assert.Throws<ArgumentException>(()=>PngLogo.Validate(bad));
        var bytes=Convert.FromBase64String(Png.Split(',')[1]); bytes[29]^=1;
        Assert.Throws<ArgumentException>(()=>PngLogo.Validate("data:image/png;base64,"+Convert.ToBase64String(bytes)));
    }
    [Fact] public void RejectsOversizedPngBeforeDisplayOrPrinting()
    {
        var bytes=Convert.FromBase64String(Png.Split(',')[1]); bytes[16]=0x7f;
        Assert.Throws<ArgumentException>(()=>PngLogo.Validate("data:image/png;base64,"+Convert.ToBase64String(bytes)));
        Assert.Throws<ArgumentException>(()=>PngLogo.Validate("data:image/png;base64,"+new string('A',1_500_000)));
    }
    [Fact] public void RejectsControlCharactersAndNonWebContactLinks()
    {
        Assert.Throws<ArgumentException>(()=>new CompanyPresentation(Guid.NewGuid(),"bad\nname",null,null,null,null,null,null,Guid.NewGuid(),DateTimeOffset.UtcNow));
        Assert.Throws<ArgumentException>(()=>new CompanyPresentation(Guid.NewGuid(),"La Rústica",null,null,null,"javascript:alert(1)",null,null,Guid.NewGuid(),DateTimeOffset.UtcNow));
    }
}
