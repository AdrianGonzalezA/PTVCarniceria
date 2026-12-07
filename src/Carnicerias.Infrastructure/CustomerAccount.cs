using System.Text;
using System.Net.Mail;
using System.Text.Json;

namespace Carnicerias.Infrastructure;

public sealed class CustomerAccount
{
    private CustomerAccount()
    {
        Code = string.Empty;
        NormalizedCode = string.Empty;
        Name = string.Empty;
    }

    public CustomerAccount(Guid companyId, string code, string name)
    {
        if (companyId == Guid.Empty)
            throw new ArgumentException("Company id is required.", nameof(companyId));

        Id = Guid.NewGuid();
        CompanyId = companyId;
        UpdateDetails(code, name);
        IsActive = true;
        CreditEnabled = false;
    }

    public Guid Id { get; private set; }
    public Guid CompanyId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string NormalizedCode { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public bool IsActive { get; private set; }
    public bool CreditEnabled { get; private set; }
    public string? Email { get; private set; }
    public string? Phone { get; private set; }
    public string? FiscalPostalCode { get; private set; }
    public string? FiscalDocumentType { get; private set; }
    public string? ArcaDataJson { get; private set; }
    public DateTimeOffset? ArcaUpdatedAtUtc { get; private set; }
    public DateTimeOffset? ProfileUpdatedAtUtc { get; private set; }
    public bool CanChargeToAccount => IsActive && CreditEnabled;
    public SaleRecipientTaxStatus? FiscalTaxStatus { get; private set; }
    public string? FiscalDocumentNumber { get; private set; }
    public string? FiscalAddress { get; private set; }
    public string? FiscalLocality { get; private set; }
    public string? FiscalProvince { get; private set; }

    public void UpdateContact(string? email,string? phone)
    {
        var nextEmail=NormalizeOptional(email,254);var nextPhone=NormalizeOptional(phone,40);
        if(nextEmail is not null && (!MailAddress.TryCreate(nextEmail,out var parsed) || parsed.Address!=nextEmail))
            throw new ArgumentException("Invalid customer email.");
        if(new[]{nextEmail,nextPhone}.Any(value=>value?.Any(char.IsControl)==true))
            throw new ArgumentException("Invalid customer contact.");
        Email=nextEmail;Phone=nextPhone;Touch();
    }
    public void UpdateFiscalIdentity(string? documentType,string? postalCode)
    {
        if(documentType is not null && documentType is not ("CUIT" or "CUIL" or "CDI" or "DNI"))
            throw new ArgumentException("Invalid customer document type.");
        var postal=NormalizeOptional(postalCode,16);
        if(postal?.Any(char.IsControl)==true)throw new ArgumentException("Invalid postal code.");
        FiscalDocumentType=documentType;FiscalPostalCode=postal;Touch();
    }
    public void RecordArcaData(string json,DateTimeOffset at)
    {
        if(json.Length>1_000_000)throw new ArgumentException("Registry data too large.");
        using var parsed=JsonDocument.Parse(json);
        if(parsed.RootElement.ValueKind!=JsonValueKind.Object)throw new ArgumentException("Invalid registry data.");
        ArcaDataJson=json;ArcaUpdatedAtUtc=at.ToUniversalTime();Touch();
    }
    private void Touch(){var now=DateTimeOffset.UtcNow;ProfileUpdatedAtUtc=new DateTimeOffset(now.Ticks-now.Ticks%10,TimeSpan.Zero);}

    public void UpdateFiscalProfile(SaleRecipientTaxStatus? taxStatus, string? documentNumber,
        string? address, string? locality, string? province)
    {
        if (taxStatus is null)
        {
            if (!string.IsNullOrWhiteSpace(documentNumber) || !string.IsNullOrWhiteSpace(address) ||
                !string.IsNullOrWhiteSpace(locality) || !string.IsNullOrWhiteSpace(province))
                throw new ArgumentException("A fiscal tax status is required for fiscal details.");
            FiscalTaxStatus = null;
            FiscalDocumentNumber = null;
            FiscalAddress = null;
            FiscalLocality = null;
            FiscalProvince = null;
            FiscalPostalCode=null;FiscalDocumentType=null;Touch();
            return;
        }

        if (!Enum.IsDefined(taxStatus.Value))
            throw new ArgumentException("Invalid fiscal tax status.", nameof(taxStatus));
        var status = taxStatus.Value switch
        {
            SaleRecipientTaxStatus.FinalConsumer => "finalConsumer",
            SaleRecipientTaxStatus.Registered => "registered",
            SaleRecipientTaxStatus.SmallTaxpayer => "smallTaxpayer",
            SaleRecipientTaxStatus.Exempt => "exempt",
            _ => throw new ArgumentException("Invalid fiscal tax status.", nameof(taxStatus))
        };
        var fiscal = SaleDocumentChoice.Create("electronicInvoice", status, Name,
            documentNumber, address, 1m);
        var normalizedLocality = NormalizeOptional(locality, 100);
        var normalizedProvince = NormalizeOptional(province, 100);
        FiscalTaxStatus = taxStatus;
        FiscalDocumentNumber = fiscal.RecipientDocumentNumber;
        FiscalAddress = fiscal.RecipientAddress;
        FiscalLocality = normalizedLocality;
        FiscalProvince = normalizedProvince;
        Touch();
    }

    private static string? NormalizeOptional(string? value, int maximum)
    {
        var normalized = value?.Trim().Normalize(NormalizationForm.FormKC);
        if (normalized?.Length > maximum) throw new ArgumentException("Fiscal detail is too long.");
        return string.IsNullOrWhiteSpace(normalized) ? null : normalized;
    }

    public void UpdateDetails(string code, string name)
    {
        var trimmedCode = code?.Trim().Normalize(NormalizationForm.FormKC);
        var trimmedName = name?.Trim().Normalize(NormalizationForm.FormKC);
        if (string.IsNullOrWhiteSpace(trimmedCode) || trimmedCode.Length > 80)
            throw new ArgumentException("Customer code must be between 1 and 80 characters.", nameof(code));
        if (string.IsNullOrWhiteSpace(trimmedName) || trimmedName.Length > 200)
            throw new ArgumentException("Customer name must be between 1 and 200 characters.", nameof(name));

        Code = trimmedCode;
        NormalizedCode = trimmedCode.ToUpperInvariant();
        Name = trimmedName;
        Touch();
    }

    public void EnableCredit()
    {
        if (!IsActive)
            throw new InvalidOperationException("Inactive customers cannot be enabled for credit.");
        CreditEnabled = true;
    }

    public void DisableCredit() => CreditEnabled = false;

    public void Activate() => IsActive = true;

    public void Deactivate()
    {
        IsActive = false;
        CreditEnabled = false;
    }
}
