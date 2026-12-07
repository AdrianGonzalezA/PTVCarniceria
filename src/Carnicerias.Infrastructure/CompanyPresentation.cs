using System.Net.Mail;
namespace Carnicerias.Infrastructure;

public sealed class CompanyPresentation
{
    private CompanyPresentation() { }
    public CompanyPresentation(Guid companyId,string displayName,string? address,string? phone,string? email,
        string? website,string? screenLogoDataUrl,string? printLogoDataUrl,Guid actor,DateTimeOffset at)
    {
        if(companyId==Guid.Empty) throw new ArgumentException("Company is required.");
        CompanyId=companyId; Update(displayName,address,phone,email,website,screenLogoDataUrl,printLogoDataUrl,actor,at);
    }
    public Guid CompanyId {get;private set;}
    public string DisplayName {get;private set;} = string.Empty;
    public string? Address {get;private set;}
    public string? Phone {get;private set;}
    public string? Email {get;private set;}
    public string? Website {get;private set;}
    public string? ScreenLogoDataUrl {get;private set;}
    public string? PrintLogoDataUrl {get;private set;}
    public Guid UpdatedByUserId {get;private set;}
    public DateTimeOffset UpdatedAtUtc {get;private set;}
    public void Update(string displayName,string? address,string? phone,string? email,string? website,
        string? screenLogoDataUrl,string? printLogoDataUrl,Guid actor,DateTimeOffset at)
    {
        var name=Text(displayName,200); if(name is null || actor==Guid.Empty) throw new ArgumentException("Name and actor are required.");
        var normalizedEmail=Text(email,254);
        if(normalizedEmail is not null && (!MailAddress.TryCreate(normalizedEmail,out var mail) || mail.Address!=normalizedEmail))
            throw new ArgumentException("Invalid email.");
        var normalizedWebsite=Text(website,300);
        if(normalizedWebsite is not null && (!Uri.TryCreate(normalizedWebsite,UriKind.Absolute,out var uri) ||
            uri.Scheme is not ("http" or "https") || !string.IsNullOrEmpty(uri.UserInfo))) throw new ArgumentException("Invalid website.");
        var screen=PngLogo.Validate(screenLogoDataUrl); var print=PngLogo.Validate(printLogoDataUrl);
        var normalizedAddress=Text(address,300); var normalizedPhone=Text(phone,40);
        DisplayName=name; Address=normalizedAddress; Phone=normalizedPhone; Email=normalizedEmail; Website=normalizedWebsite;
        ScreenLogoDataUrl=screen; PrintLogoDataUrl=print; UpdatedByUserId=actor; UpdatedAtUtc=at.ToUniversalTime();
    }
    private static string? Text(string? value,int maximum)
    {
        if(value is null) return null;
        if(value.Length>maximum || value.Any(char.IsControl)) throw new ArgumentException("Invalid company text.");
        return string.IsNullOrWhiteSpace(value)?null:value.Trim();
    }
}
