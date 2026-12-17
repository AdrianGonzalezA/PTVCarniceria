namespace Carnicerias.Infrastructure;
public enum CloverPaymentStatus { Submitted, Pending, Approved, Rejected, NeedsReconciliation }
public sealed record CloverPaymentEvidence(string ExternalId,string MerchantId,string DeviceId,string? PaymentId,
    long? AmountCents,string? Currency,bool Retrieved,bool Closed,bool Offline,string? Result);

/// <summary>Persisted before transport. A submitted reference is only queried, never sent twice.</summary>
public sealed class CloverPaymentIntent
{
    private CloverPaymentIntent() { }
    public CloverPaymentIntent(Guid companyId,Guid branchId,Guid draftId,Guid shiftId,Guid cashierId,Guid terminalId,
        Guid checkoutId,Guid instrumentId,string clientId,string merchantId,string deviceId,string raid,decimal amount,DateTimeOffset now,string paymentMode="card")
    {
        if(paymentMode is not ("card" or "qr"))throw new ArgumentException("Invalid Clover mode.");
        PaymentMode=paymentMode;
        if(new[]{companyId,branchId,draftId,shiftId,cashierId,terminalId,checkoutId,instrumentId}.Any(x=>x==Guid.Empty)||
            !CloverRegisterSettings.ValidBinding(clientId,merchantId,raid,deviceId)||amount<=0||amount>999999999.99m||decimal.Round(amount,2)!=amount)
            throw new ArgumentException("Invalid Clover payment context.");
        Id=Guid.NewGuid();CompanyId=companyId;BranchId=branchId;SaleDraftId=draftId;CashierShiftId=shiftId;CashierId=cashierId;
        PosTerminalId=terminalId;SaleCheckoutId=checkoutId;CheckoutInstrumentId=instrumentId;ClientId=clientId;MerchantId=merchantId;
        DeviceId=deviceId;RemoteApplicationId=raid;Amount=amount;ExternalId=Id.ToString("N");ExternalReferenceId=ExternalId[..12];
        Status=CloverPaymentStatus.Submitted;CreatedAtUtc=now;UpdatedAtUtc=now;
    }
    public string PaymentMode {get;private set;}="card";
    public Guid Id {get;private set;}
    public Guid CompanyId {get;private set;}
    public Guid BranchId {get;private set;}
    public Guid SaleDraftId {get;private set;}
    public Guid CashierShiftId {get;private set;}
    public Guid CashierId {get;private set;}
    public Guid PosTerminalId {get;private set;}
    public Guid SaleCheckoutId {get;private set;}
    public Guid CheckoutInstrumentId {get;private set;}
    public string ClientId {get;private set;}=string.Empty;
    public string MerchantId {get;private set;}=string.Empty;
    public string DeviceId {get;private set;}=string.Empty;
    public string RemoteApplicationId {get;private set;}=string.Empty;
    public string ExternalId {get;private set;}=string.Empty;
    public string ExternalReferenceId {get;private set;}=string.Empty;
    public decimal Amount {get;private set;}
    public long AmountCents=>checked((long)(Amount*100m));
    public CloverPaymentStatus Status {get;private set;}
    public string? ProviderPaymentId {get;private set;}
    public Guid? ConfirmedSaleId {get;private set;}
    public string LastReason {get;private set;}="SUBMITTED";
    public DateTimeOffset CreatedAtUtc {get;private set;}
    public DateTimeOffset UpdatedAtUtc {get;private set;}
    public void Observe(string status,CloverPaymentEvidence evidence,string? reason,DateTimeOffset now)
    {
        if(evidence.ExternalId!=ExternalId||evidence.MerchantId!=MerchantId||evidence.DeviceId!=DeviceId)
            throw new InvalidOperationException("Clover response context mismatch.");
        if(ConfirmedSaleId is not null)return;
        if(Status==CloverPaymentStatus.Rejected)return;
        if(status=="Approved")
        {
            if(!ValidApproval(evidence)||ProviderPaymentId is not null&&ProviderPaymentId!=evidence.PaymentId)
                throw new InvalidOperationException("Clover approval was not independently verified.");
            ProviderPaymentId=evidence.PaymentId;Status=CloverPaymentStatus.Approved;
        }
        else if(ProviderPaymentId is not null)Status=CloverPaymentStatus.NeedsReconciliation;
        else Status=status switch {"Rejected"=>CloverPaymentStatus.Rejected,"Pending"=>CloverPaymentStatus.Pending,_=>CloverPaymentStatus.NeedsReconciliation};
        LastReason=reason is {Length:>0 and <=80}&&reason.All(c=>char.IsAsciiLetterOrDigit(c)||c=='_')?reason:"AWAITING_CONFIRMATION";
        UpdatedAtUtc=now;
    }
    public bool ValidApproval(CloverPaymentEvidence evidence) => evidence.ExternalId==ExternalId&&evidence.MerchantId==MerchantId&&
        evidence.DeviceId==DeviceId&&evidence.Retrieved&&evidence.Closed&&!evidence.Offline&&evidence.Result=="SUCCESS"&&
        evidence.Currency=="ARS"&&evidence.AmountCents==AmountCents&&evidence.PaymentId is {Length:>0 and <=100}&&
        evidence.PaymentId.All(c=>char.IsAsciiLetterOrDigit(c)||c is '_' or '-');
    public void ApplyToSale(Guid saleId,DateTimeOffset now)
    {
        if(Status!=CloverPaymentStatus.Approved||saleId==Guid.Empty||ProviderPaymentId is null||ConfirmedSaleId is not null&&ConfirmedSaleId!=saleId)
            throw new InvalidOperationException("Only a verified Clover payment can settle its sale once.");
        ConfirmedSaleId=saleId;UpdatedAtUtc=now;
    }
}
