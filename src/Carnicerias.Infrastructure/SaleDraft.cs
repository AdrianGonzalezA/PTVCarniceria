namespace Carnicerias.Infrastructure;

public enum SaleDraftStatus
{
    Draft,
    Cancelled,
    Confirmed
}

public enum SaleTicketSlot
{
    A,
    B,
    C,
    D
}

public enum SaleWeightSource
{
    Unspecified,
    SerialScale,
    ManualPinOverride,
    ExternalScaleLabel,
    ManualWithoutScale
}

public sealed class SaleDraft
{
    private SaleDraft() { }

    public SaleDraft(Guid companyId, Guid branchId, Guid userId, Guid priceListId,
        DateTimeOffset createdAtUtc, Guid? posTerminalId = null, Guid? cashierShiftId = null,
        SaleTicketSlot ticketSlot = SaleTicketSlot.A)
    {
        if (posTerminalId == Guid.Empty || cashierShiftId == Guid.Empty ||
            (posTerminalId is null) != (cashierShiftId is null) || !Enum.IsDefined(ticketSlot))
            throw new ArgumentException("Terminal and shift ids must be provided together.");
        Id = Guid.NewGuid();
        CompanyId = companyId;
        BranchId = branchId;
        UserId = userId;
        PosTerminalId = posTerminalId;
        CashierShiftId = cashierShiftId;
        TicketSlot = ticketSlot;
        PriceListId = priceListId;
        CreatedAtUtc = createdAtUtc.ToUniversalTime();
        UpdatedAtUtc = CreatedAtUtc;
    }

    public static SaleDraft ImportOffline(Guid operationId, Guid companyId, Guid branchId, Guid cashierId, Guid priceListId, Guid terminalId, Guid shiftId, DateTimeOffset occurredAtUtc)
    {
        if(operationId==Guid.Empty)throw new ArgumentException("Offline operation id required.",nameof(operationId));
        return new SaleDraft(companyId,branchId,cashierId,priceListId,occurredAtUtc,terminalId,shiftId){Id=operationId};
    }

    public Guid Id { get; private set; }
    public Guid CompanyId { get; private set; }
    public Guid BranchId { get; private set; }
    public Guid UserId { get; private set; }
    public Guid? PosTerminalId { get; private set; }
    public Guid? CashierShiftId { get; private set; }
    public SaleTicketSlot TicketSlot { get; private set; }
    public Guid PriceListId { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }
    public SaleDraftStatus Status { get; private set; }
    public DateTimeOffset? CancelledAtUtc { get; private set; }
    public Guid? CancelledByUserId { get; private set; }
    public Guid? ConfirmedSaleId { get; private set; }
    public DateTimeOffset? ConfirmedAtUtc { get; private set; }
    public decimal DiscountAmount { get; private set; }
    public string? DiscountReason { get; private set; }
    public decimal TotalAfterDiscount => Lines.Sum(line => decimal.Round(line.Quantity * line.UnitPrice,
        2, MidpointRounding.AwayFromZero)) - DiscountAmount;
    public List<SaleDraftLine> Lines { get; private set; } = [];

    public void ReplaceLines(IEnumerable<SaleDraftLine> lines, DateTimeOffset updatedAtUtc)
    {
        var requestedLines = lines.ToDictionary(line =>
            (line.ProductId, line.InventoryPieceId, line.ScaleLabelReference,
                line.ScaleManualOverrideId));
        foreach (var existingLine in Lines.ToArray())
        {
            if (requestedLines.Remove((existingLine.ProductId, existingLine.InventoryPieceId,
                    existingLine.ScaleLabelReference, existingLine.ScaleManualOverrideId),
                    out var requestedLine))
                existingLine.UpdateDetails(requestedLine.Quantity, requestedLine.PieceCount);
            else
                Lines.Remove(existingLine);
        }
        Lines.AddRange(requestedLines.Values);
        UpdatedAtUtc = updatedAtUtc.ToUniversalTime();
    }

    public void SetDiscount(decimal amount, string? reason)
    {
        if (amount < 0 || decimal.Round(amount, 2) != amount ||
            (amount > 0 && amount >= Lines.Sum(line => decimal.Round(line.Quantity * line.UnitPrice,
                2, MidpointRounding.AwayFromZero))))
            throw new ArgumentOutOfRangeException(nameof(amount));
        var normalized = reason?.Trim();
        if (amount > 0 && (string.IsNullOrWhiteSpace(normalized) || normalized.Length is < 10 or > 200))
            throw new ArgumentException("A reason between 10 and 200 characters is required.", nameof(reason));
        DiscountAmount = amount;
        DiscountReason = amount > 0 ? normalized : null;
    }

    public void Cancel(Guid userId, DateTimeOffset cancelledAtUtc)
    {
        if (Status != SaleDraftStatus.Draft || userId == Guid.Empty)
            throw new InvalidOperationException("Only an active draft can be cancelled.");
        Status = SaleDraftStatus.Cancelled;
        CancelledAtUtc = cancelledAtUtc.ToUniversalTime();
        CancelledByUserId = userId;
        UpdatedAtUtc = CancelledAtUtc.Value;
    }

    public void Confirm(Guid saleId, DateTimeOffset confirmedAtUtc)
    {
        if (Status != SaleDraftStatus.Draft || saleId == Guid.Empty)
            throw new InvalidOperationException("Only an active draft can be confirmed.");
        Status = SaleDraftStatus.Confirmed;
        ConfirmedSaleId = saleId;
        ConfirmedAtUtc = confirmedAtUtc.ToUniversalTime();
        UpdatedAtUtc = ConfirmedAtUtc.Value;
    }
}

public sealed class SaleDraftLine
{
    private SaleDraftLine()
    {
        ProductCode = string.Empty;
        ProductName = string.Empty;
        Unit = string.Empty;
    }

    public SaleDraftLine(Guid companyId, Guid productId, string productCode, string productName,
        string unit, ProductSaleMode saleMode, decimal quantity, decimal unitPrice,
        Guid? inventoryPieceId = null, string? pieceIdentifier = null, int? pieceCount = null,
        string? scaleLabelReference = null, Guid? scaleManualOverrideId = null,
        bool scaleReadFromDevice = false)
    {
        ValidatePieceCount(saleMode, inventoryPieceId, pieceCount);
        Id = Guid.NewGuid();
        CompanyId = companyId;
        ProductId = productId;
        ProductCode = productCode;
        ProductName = productName;
        Unit = unit;
        SaleMode = saleMode;
        Quantity = quantity;
        UnitPrice = unitPrice;
        InventoryPieceId = inventoryPieceId;
        PieceIdentifier = pieceIdentifier;
        PieceCount = pieceCount;
        ScaleLabelReference = scaleLabelReference;
        ScaleManualOverrideId = scaleManualOverrideId;
        WeightSource = saleMode == ProductSaleMode.Unit || inventoryPieceId is not null
            ? SaleWeightSource.Unspecified
            : scaleLabelReference is not null ? SaleWeightSource.ExternalScaleLabel
            : scaleManualOverrideId is not null ? SaleWeightSource.ManualPinOverride
            : scaleReadFromDevice ? SaleWeightSource.SerialScale
            : SaleWeightSource.ManualWithoutScale;
    }

    public Guid Id { get; private set; }
    public Guid SaleDraftId { get; private set; }
    public Guid CompanyId { get; private set; }
    public Guid ProductId { get; private set; }
    public string ProductCode { get; private set; }
    public string ProductName { get; private set; }
    public string Unit { get; private set; }
    public ProductSaleMode SaleMode { get; private set; }
    public decimal Quantity { get; private set; }
    public decimal UnitPrice { get; private set; }
    public Guid? InventoryPieceId { get; private set; }
    public string? PieceIdentifier { get; private set; }
    public int? PieceCount { get; private set; }
    public string? ScaleLabelReference { get; private set; }
    public Guid? ScaleManualOverrideId { get; private set; }
    public SaleWeightSource WeightSource { get; private set; }

    public void UpdateDetails(decimal quantity, int? pieceCount)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);
        ValidatePieceCount(SaleMode, InventoryPieceId, pieceCount);
        Quantity = quantity;
        PieceCount = pieceCount;
    }

    private static void ValidatePieceCount(ProductSaleMode saleMode, Guid? inventoryPieceId,
        int? pieceCount)
    {
        if (pieceCount is <= 0 or > 10000)
            throw new ArgumentOutOfRangeException(nameof(pieceCount));
        if ((saleMode == ProductSaleMode.Unit && pieceCount is not null) ||
            (inventoryPieceId is not null && pieceCount is not null and not 1))
            throw new ArgumentException("Physical piece count must match the sale mode and tracked piece.",
                nameof(pieceCount));
    }
}
