using Carnicerias.Domain.Sales;
namespace Carnicerias.Infrastructure;

public sealed class SaleReturn
{
    private SaleReturn() { }
    public SaleReturn(Guid companyId,Guid branchId,Guid saleId,Guid cashierId,Guid shiftId,Guid terminalId,
        Guid operationId,string requestHash,string reason,bool fiscalRequired,IReadOnlyList<SaleReturnLine> lines,
        IReadOnlyList<SaleReturnRefund> refunds,decimal accountAmount,DateTimeOffset now)
    {
        if(new[]{companyId,branchId,saleId,cashierId,shiftId,terminalId,operationId}.Any(x=>x==Guid.Empty)||
            string.IsNullOrWhiteSpace(reason)||reason.Trim().Length is <5 or >240||
            string.IsNullOrWhiteSpace(requestHash)||requestHash.Length>64||accountAmount<0||decimal.Round(accountAmount,2)!=accountAmount)
            throw new ArgumentException("RETURN_INVALID");
        SaleReturnCalculation.ValidateChoices(lines.Select(l=>l.SaleLineId).ToArray());
        if(refunds.Count>50||refunds.Select(r=>r.SalePaymentId).Distinct().Count()!=refunds.Count||
            lines.Sum(l=>l.Total)<=0||lines.Sum(l=>l.Total)!=refunds.Sum(r=>r.Amount)+accountAmount)
            throw new ArgumentException("RETURN_SETTLEMENT_MISMATCH");
        Id=Guid.NewGuid();CompanyId=companyId;BranchId=branchId;SaleId=saleId;CashierId=cashierId;
        CashierShiftId=shiftId;PosTerminalId=terminalId;OperationId=operationId;RequestHash=requestHash;
        Reason=reason.Trim();FiscalRequired=fiscalRequired;CreatedAtUtc=now.ToUniversalTime();
        Lines.AddRange(lines);Refunds.AddRange(refunds);Total=lines.Sum(l=>l.Total);AccountAmount=accountAmount;
    }
    public Guid Id {get;private set;}
    public long Number {get;private set;}
    public Guid CompanyId {get;private set;}
    public Guid BranchId {get;private set;}
    public Guid SaleId {get;private set;}
    public Guid CashierId {get;private set;}
    public Guid CashierShiftId {get;private set;}
    public Guid PosTerminalId {get;private set;}
    public Guid OperationId {get;private set;}
    public string RequestHash {get;private set;}=string.Empty;
    public string Reason {get;private set;}=string.Empty;
    public decimal Total {get;private set;}
    public decimal AccountAmount {get;private set;}
    public bool FiscalRequired {get;private set;}
    public Guid? CreditNoteId {get;private set;}
    public DateTimeOffset CreatedAtUtc {get;private set;}
    public DateTimeOffset? CompletedAtUtc {get;private set;}
    public Guid? CompletedByUserId {get;private set;}
    public Guid? CompletedCashierShiftId {get;private set;}
    public DateTimeOffset? CanceledAtUtc {get;private set;}
    public Guid? CanceledByUserId {get;private set;}
    public List<SaleReturnLine> Lines {get;private set;}=[];
    public List<SaleReturnRefund> Refunds {get;private set;}=[];
    public bool FiscalReady=>!FiscalRequired||CreditNoteId is not null;
    public void AuthorizeCreditNote(Guid id)
    {
        if(id==Guid.Empty||CanceledAtUtc is not null||!FiscalRequired||CreditNoteId is not null)
            throw new InvalidOperationException("RETURN_FISCAL_STATE_INVALID");
        CreditNoteId=id;
    }
    public void Complete(DateTimeOffset now,Guid? actor=null,Guid? shiftId=null)
    {
        if(!FiscalReady||CompletedAtUtc is not null||CanceledAtUtc is not null||
            Refunds.Any(r=>r.Status!=SaleReturnRefundStatus.Completed))throw new InvalidOperationException("RETURN_NOT_READY");
        CompletedAtUtc=now.ToUniversalTime();CompletedByUserId=actor??CashierId;CompletedCashierShiftId=shiftId??CashierShiftId;
    }
    public void Cancel(DateTimeOffset now,Guid? actor=null)
    {
        if(CompletedAtUtc is not null||CanceledAtUtc is not null||CreditNoteId is not null||
            Refunds.Any(r=>r.Status!=SaleReturnRefundStatus.Pending))throw new InvalidOperationException("RETURN_CANNOT_CANCEL");
        CanceledAtUtc=now.ToUniversalTime();CanceledByUserId=actor??CashierId;
    }
}

public sealed class SaleReturnLine
{
    private SaleReturnLine() { }
    public SaleReturnLine(ReturnLineAmounts line)
    {
        Id=Guid.NewGuid();SaleLineId=line.SaleLineId;Quantity=line.Quantity;Restock=line.Restock;
        Total=line.Total;TaxableBase=line.TaxableBase;TaxAmount=line.TaxAmount;TaxTreatment=line.TaxTreatment;TaxRatePercent=line.TaxRatePercent;
    }
    public Guid Id {get;private set;}
    public Guid SaleReturnId {get;private set;}
    public Guid SaleLineId {get;private set;}
    public decimal Quantity {get;private set;}
    public bool Restock {get;private set;}
    public decimal Total {get;private set;}
    public decimal TaxableBase {get;private set;}
    public decimal TaxAmount {get;private set;}
    public SaleTaxTreatment? TaxTreatment {get;private set;}
    public decimal? TaxRatePercent {get;private set;}
    public ReturnLineAmounts Amounts()=>new(SaleLineId,Quantity,Restock,Total,TaxableBase,TaxAmount,TaxTreatment,TaxRatePercent);
}

public enum SaleReturnRefundStatus {Pending,Processing,Completed,Uncertain,Failed}
public sealed class SaleReturnRefund
{
    private SaleReturnRefund() { }
    public SaleReturnRefund(Guid salePaymentId,PaymentMethod method,decimal amount)
    {
        if(salePaymentId==Guid.Empty||!Enum.IsDefined(method)||amount<=0||decimal.Round(amount,2)!=amount)
            throw new ArgumentException("RETURN_REFUND_INVALID");
        Id=Guid.NewGuid();SalePaymentId=salePaymentId;Method=method;Amount=amount;
    }
    public Guid Id {get;private set;}
    public Guid SaleReturnId {get;private set;}
    public Guid SalePaymentId {get;private set;}
    public PaymentMethod Method {get;private set;}
    public decimal Amount {get;private set;}
    public SaleReturnRefundStatus Status {get;private set;}
    public string? Reference {get;private set;}
    public string? ProviderRefundId {get;private set;}
    public void RecordProviderRefund(string id)
    {
        if(id.Length is <1 or >100||!id.All(c=>char.IsAsciiLetterOrDigit(c)||c is '_' or '-')||ProviderRefundId is not null&&ProviderRefundId!=id)throw new ArgumentException("RETURN_REFUND_REFERENCE_INVALID");
        ProviderRefundId=id;
    }
    public DateTimeOffset? ConfirmedAtUtc {get;private set;}
    public DateTimeOffset? StartedAtUtc {get;private set;}
    public Guid? ProcessingShiftId {get;private set;}
    public Guid? ConfirmedByUserId {get;private set;}
    public void BeginProcessing(DateTimeOffset? now=null,Guid? shiftId=null)
    {
        if(Status is SaleReturnRefundStatus.Completed or SaleReturnRefundStatus.Failed)throw new InvalidOperationException("RETURN_ALREADY_REFUNDED");
        StartedAtUtc??=now??DateTimeOffset.UtcNow;ProcessingShiftId=shiftId;Status=SaleReturnRefundStatus.Processing;
    }
    public void MarkFailed(){if(Status==SaleReturnRefundStatus.Completed||ProviderRefundId is null)throw new InvalidOperationException("RETURN_REFUND_STATE_INVALID");Status=SaleReturnRefundStatus.Failed;}
    public void MarkUncertain(){if(Status!=SaleReturnRefundStatus.Completed)Status=SaleReturnRefundStatus.Uncertain;}
    public void Confirm(string reference,DateTimeOffset now,Guid? actor=null)
    {
        if(Status is SaleReturnRefundStatus.Completed or SaleReturnRefundStatus.Failed)throw new InvalidOperationException("RETURN_ALREADY_REFUNDED");
        if(string.IsNullOrWhiteSpace(reference)||reference.Trim().Length>200)throw new ArgumentException("RETURN_REFUND_REFERENCE_REQUIRED");
        Status=SaleReturnRefundStatus.Completed;Reference=reference.Trim();ConfirmedAtUtc=now.ToUniversalTime();ConfirmedByUserId=actor;
    }
}
