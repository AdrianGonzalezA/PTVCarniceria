using Carnicerias.Api.Security;
using Carnicerias.Api.Catalog;
using Carnicerias.Api.Inventory;
using Carnicerias.Infrastructure;
using Carnicerias.PlatformAccess;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace Carnicerias.Api.Sales;

public static class SaleDraftEndpoints
{
    public static IEndpointRouteBuilder MapSaleDraftEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/sales/draft", (PlatformAccessDbContext db,
            OperationalContextAccessor accessor, CancellationToken cancellationToken) =>
            GetAsync("A", db, accessor, cancellationToken)).RequireOperationalContext();
        endpoints.MapPut("/api/sales/draft", (SaveSaleDraftRequest? request, PlatformAccessDbContext db,
            OperationalContextAccessor accessor, TimeProvider timeProvider, CancellationToken cancellationToken) =>
            SaveAsync("A", request, db, accessor, timeProvider, cancellationToken)).RequireOperationalContext();
        endpoints.MapDelete("/api/sales/draft", (PlatformAccessDbContext db,
            OperationalContextAccessor accessor, TimeProvider timeProvider, CancellationToken cancellationToken) =>
            CancelAsync("A", db, accessor, timeProvider, cancellationToken)).RequireOperationalContext();
        endpoints.MapGet("/api/sales/drafts", ListAsync).RequireOperationalContext();
        endpoints.MapGet("/api/sales/drafts/{slot}", GetAsync).RequireOperationalContext();
        endpoints.MapPut("/api/sales/drafts/{slot}", SaveAsync).RequireOperationalContext();
        endpoints.MapDelete("/api/sales/drafts/{slot}", CancelAsync).RequireOperationalContext();
        return endpoints;
    }

    private static async Task<IResult> ListAsync(
        PlatformAccessDbContext db,
        OperationalContextAccessor accessor,
        CancellationToken cancellationToken)
    {
        var context = accessor.Context;
        var shift = await FindOpenShiftAsync(db, accessor, cancellationToken);
        if (shift is null) return Results.Ok(Array.Empty<SaleDraftResponse>());
        var drafts = await db.SaleDrafts.AsNoTracking().Include(item => item.Lines)
            .Where(item => item.CompanyId == context.CompanyId &&
                item.BranchId == context.BranchId && item.UserId == context.UserId &&
                item.PosTerminalId == accessor.TerminalId &&
                (accessor.TerminalId == null || item.CashierShiftId == shift.Id) &&
                item.Status == SaleDraftStatus.Draft)
            .ToArrayAsync(cancellationToken);
        return Results.Ok(drafts.OrderBy(item => item.TicketSlot).Select(ToResponse).ToArray());
    }

    private static async Task<IResult> GetAsync(
        string slot,
        PlatformAccessDbContext db,
        OperationalContextAccessor accessor,
        CancellationToken cancellationToken)
    {
        if (!TryTicketSlot(slot, out var ticketSlot))
            return Error(StatusCodes.Status400BadRequest, "INVALID_TICKET_SLOT");
        var context = accessor.Context;
        var shift = await FindOpenShiftAsync(db, accessor, cancellationToken);
        if (shift is null) return Results.NoContent();
        var draft = await db.SaleDrafts.AsNoTracking().Include(item => item.Lines)
            .SingleOrDefaultAsync(item => item.CompanyId == context.CompanyId &&
                item.BranchId == context.BranchId && item.UserId == context.UserId &&
                item.PosTerminalId == accessor.TerminalId &&
                (accessor.TerminalId == null || item.CashierShiftId == shift.Id) &&
                item.TicketSlot == ticketSlot &&
                item.Status == SaleDraftStatus.Draft, cancellationToken);
        return draft is null ? Results.NoContent() : Results.Ok(ToResponse(draft));
    }

    private static async Task<IResult> SaveAsync(
        string slot,
        SaveSaleDraftRequest? request,
        PlatformAccessDbContext db,
        OperationalContextAccessor accessor,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        if (!TryTicketSlot(slot, out var ticketSlot))
            return Error(StatusCodes.Status400BadRequest, "INVALID_TICKET_SLOT");
        if (request is null || request.PriceListId == Guid.Empty || request.Lines is null ||
            request.Lines.Count is < 1 or > 100 || request.Lines.Any(line =>
                line.ProductId == Guid.Empty || line.Quantity <= 0 || line.Quantity > 10000 ||
                decimal.Round(line.Quantity, 3) != line.Quantity || line.InventoryPieceId == Guid.Empty ||
                line.ScaleLabelReference is { Length: > 80 } ||
                line.ScaleManualOverrideId == Guid.Empty) ||
            request.Lines.Select(line => (line.ProductId, line.InventoryPieceId,
                line.ScaleLabelReference, line.ScaleManualOverrideId)).Distinct().Count() != request.Lines.Count ||
            request.Lines.Where(line => line.ScaleManualOverrideId is not null)
                .Select(line => line.ScaleManualOverrideId).Distinct().Count() !=
                request.Lines.Count(line => line.ScaleManualOverrideId is not null) ||
            request.Lines.Where(line => line.InventoryPieceId is not null)
                .Select(line => line.InventoryPieceId).Distinct().Count() !=
            request.Lines.Count(line => line.InventoryPieceId is not null) ||
            request.DiscountAmount < 0 || decimal.Round(request.DiscountAmount, 2) != request.DiscountAmount ||
            (request.DiscountAmount > 0 && (string.IsNullOrWhiteSpace(request.DiscountReason) ||
                request.DiscountReason.Trim().Length is < 10 or > 200)))
            return Error(StatusCodes.Status400BadRequest, "VALIDATION_ERROR");
        if (!ScaleTicketGuard.TryGetCompleteTicketKeys(
                request.Lines.Select(line => line.ScaleLabelReference), out var scaleTicketKeys))
            return Error(StatusCodes.Status400BadRequest, "INVALID_SCALE_TICKET");

        var context = accessor.Context;
        if (request.DiscountAmount > 0 &&
            !context.Permissions.Contains(PlatformPermissionCatalog.PosDiscountApply))
            return Error(StatusCodes.Status403Forbidden, "DISCOUNT_FORBIDDEN");
        try
        {
            var now = timeProvider.GetUtcNow();
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            var shift = await FindOpenShiftAsync(db, accessor, cancellationToken);
            if (shift is null) return Error(StatusCodes.Status409Conflict, "CASHIER_SHIFT_REQUIRED");
            var terminalScalePort = accessor.TerminalId is Guid terminalId
                ? await db.PosTerminals.AsNoTracking().Where(item => item.Id == terminalId &&
                    item.CompanyId == context.CompanyId && item.BranchId == context.BranchId)
                    .Select(item => item.ScalePort).SingleOrDefaultAsync(cancellationToken)
                : null;
            var hasAssignedScale = terminalScalePort is not null;
            var listAvailable = await (
                from assignment in db.BranchPriceLists
                join list in db.PriceLists on assignment.PriceListId equals list.Id
                where assignment.CompanyId == context.CompanyId && assignment.BranchId == context.BranchId &&
                      assignment.PriceListId == request.PriceListId && assignment.IsActive && list.IsActive
                select assignment.PriceListId).AnyAsync(cancellationToken);
            if (!listAvailable) return Error(StatusCodes.Status403Forbidden, "PRICE_LIST_NOT_AVAILABLE");

            var draft = await db.SaleDrafts.Include(item => item.Lines)
                .SingleOrDefaultAsync(item => item.CompanyId == context.CompanyId &&
                    item.BranchId == context.BranchId && item.UserId == context.UserId &&
                    item.PosTerminalId == accessor.TerminalId &&
                    (accessor.TerminalId == null || item.CashierShiftId == shift.Id) &&
                    item.TicketSlot == ticketSlot &&
                    item.Status == SaleDraftStatus.Draft, cancellationToken);
            if (draft is not null && !await SaleDraftTransactionLock.AcquireAsync(db,
                    context.CompanyId, context.BranchId, draft.Id, cancellationToken))
                return Error(StatusCodes.Status409Conflict, "SALE_DRAFT_CONFLICT");
            if (draft is null && await db.SaleDrafts.AnyAsync(item =>
                    item.CompanyId == context.CompanyId && item.BranchId == context.BranchId &&
                    item.UserId == context.UserId && item.TicketSlot == ticketSlot &&
                    item.Status == SaleDraftStatus.Draft, cancellationToken))
                return Error(StatusCodes.Status409Conflict, "DRAFT_BELONGS_TO_OTHER_SHIFT");
            if (draft is not null && draft.PriceListId != request.PriceListId)
                return Error(StatusCodes.Status409Conflict, "DRAFT_PRICE_LIST_LOCKED");
            if (draft is not null && await db.SaleCheckouts.AnyAsync(item =>
                    item.CompanyId == context.CompanyId && item.SaleDraftId == draft.Id &&
                    item.Status != SaleCheckoutStatus.Prepared &&
                    item.Status != SaleCheckoutStatus.Canceled, cancellationToken))
                return Error(StatusCodes.Status409Conflict, "CHECKOUT_IN_PROGRESS");
            if (draft is not null && await HasActiveMercadoPagoOrderAsync(db, draft.Id, cancellationToken))
                return Error(StatusCodes.Status409Conflict, "MERCADO_PAGO_ORDER_ACTIVE");
            var scaleTicketConflict = await ScaleTicketGuard.CheckAndLockAsync(db,
                context.CompanyId, context.BranchId, draft?.Id ?? Guid.Empty,
                scaleTicketKeys, cancellationToken);
            if (scaleTicketConflict is not null)
                return Error(StatusCodes.Status409Conflict, scaleTicketConflict);

            var currentDraftId = draft?.Id ?? Guid.Empty;
            var requestedPieces = new Dictionary<Guid, InventoryPiece>();
            var lines = new List<SaleDraftLine>(request.Lines.Count);
            foreach (var requestedLine in request.Lines)
            {
                var product = await db.CatalogProducts.AsNoTracking().SingleOrDefaultAsync(item =>
                    item.CompanyId == context.CompanyId && item.Id == requestedLine.ProductId && item.IsActive,
                    cancellationToken);
                if (product is null) return Error(StatusCodes.Status400BadRequest, "PRODUCT_NOT_AVAILABLE");
                var existingLine = draft?.Lines.SingleOrDefault(line => line.ProductId == product.Id &&
                    line.InventoryPieceId == requestedLine.InventoryPieceId &&
                    line.ScaleLabelReference == requestedLine.ScaleLabelReference &&
                    line.ScaleManualOverrideId == requestedLine.ScaleManualOverrideId);
                if (existingLine?.ScaleManualOverrideId is not null &&
                    existingLine.Quantity != requestedLine.Quantity)
                    return Error(StatusCodes.Status409Conflict, "SCALE_OVERRIDE_WEIGHT_LOCKED");
                var saleMode = existingLine?.SaleMode ?? product.SaleMode;
                if ((saleMode == ProductSaleMode.Unit && requestedLine.Quantity != decimal.Truncate(requestedLine.Quantity)) ||
                    (saleMode == ProductSaleMode.Weight && requestedLine.Quantity <= 0))
                    return Error(StatusCodes.Status400BadRequest, "INVALID_PRODUCT_QUANTITY");
                if (requestedLine.PieceCount is <= 0 or > 10000 ||
                    (saleMode == ProductSaleMode.Unit && requestedLine.PieceCount is not null) ||
                    (requestedLine.InventoryPieceId is not null && requestedLine.PieceCount is not null and not 1))
                    return Error(StatusCodes.Status400BadRequest, "INVALID_PIECE_COUNT");

                if (requestedLine.ScaleLabelReference is not null &&
                    (requestedLine.InventoryPieceId is not null ||
                     requestedLine.ScaleManualOverrideId is not null ||
                     requestedLine.ScaleReadFromDevice || saleMode != ProductSaleMode.Weight ||
                     !KretzScaleLabel.TryDecode(requestedLine.ScaleLabelReference, out var label) ||
                     (existingLine is null && product.ScalePlu != label.Plu) ||
                     requestedLine.Quantity != label.WeightKg))
                    return Error(StatusCodes.Status400BadRequest, "INVALID_SCALE_LABEL");
                if (requestedLine.ScaleManualOverrideId is not null &&
                    (requestedLine.InventoryPieceId is not null || saleMode != ProductSaleMode.Weight ||
                     requestedLine.ScaleReadFromDevice ||
                     existingLine is null && !hasAssignedScale) ||
                    requestedLine.ScaleReadFromDevice &&
                    (requestedLine.InventoryPieceId is not null || saleMode != ProductSaleMode.Weight ||
                     existingLine is null && !hasAssignedScale) ||
                    existingLine is null && saleMode == ProductSaleMode.Weight &&
                    requestedLine.InventoryPieceId is null &&
                    requestedLine.ScaleLabelReference is null && hasAssignedScale &&
                    requestedLine.ScaleManualOverrideId is null && !requestedLine.ScaleReadFromDevice)
                    return Error(StatusCodes.Status409Conflict, "SCALE_READING_REQUIRED");

                InventoryPiece? piece = null;
                if (requestedLine.InventoryPieceId is Guid pieceId)
                {
                    piece = await db.InventoryPieces.AsNoTracking().SingleOrDefaultAsync(item =>
                        item.Id == pieceId && item.CompanyId == context.CompanyId &&
                        item.BranchId == context.BranchId && item.ProductId == product.Id,
                        cancellationToken);
                    if (piece is null || saleMode != ProductSaleMode.Weight ||
                        piece.ReceivedWeightKg != requestedLine.Quantity)
                        return Error(StatusCodes.Status409Conflict, "PIECE_NOT_AVAILABLE");
                    if (existingLine is not null && (piece.Status != InventoryPieceStatus.Reserved ||
                        piece.ReservedBySaleDraftId != currentDraftId))
                        return Error(StatusCodes.Status409Conflict, "PIECE_RESERVATION_MISSING");
                    if (existingLine is null && piece.Status == InventoryPieceStatus.HistoricalUnverified)
                        return Error(StatusCodes.Status409Conflict, "PIECE_RECONCILIATION_REQUIRED");
                    if (existingLine is null && piece.Status != InventoryPieceStatus.Available)
                        return Error(StatusCodes.Status409Conflict, "PIECE_ALREADY_USED");
                    if (draft is not null && existingLine is null &&
                        await db.InventoryPieceStateEvents.AnyAsync(item =>
                            item.PieceId == pieceId && item.CompanyId == context.CompanyId &&
                            item.BranchId == context.BranchId && item.SaleDraftId == draft.Id &&
                            item.Kind == InventoryPieceEventKind.AdminReleased, cancellationToken))
                        return Error(StatusCodes.Status409Conflict, "PIECE_RELEASED_BY_ADMIN");
                    if (await db.ActiveInventoryPieceSaleLines().AnyAsync(line => line.InventoryPieceId == pieceId, cancellationToken) ||
                        await db.Set<SaleDraftLine>().AnyAsync(line => line.InventoryPieceId == pieceId &&
                            line.SaleDraftId != currentDraftId && db.SaleDrafts.Any(other =>
                                other.Id == line.SaleDraftId && other.Status == SaleDraftStatus.Draft), cancellationToken))
                        return Error(StatusCodes.Status409Conflict, "PIECE_ALREADY_USED");
                    requestedPieces.Add(pieceId, piece);
                }

                var price = existingLine?.UnitPrice ?? await db.ProductPrices.AsNoTracking()
                    .Where(item => item.CompanyId == context.CompanyId && item.PriceListId == request.PriceListId &&
                        item.ProductId == product.Id && item.EffectiveFromUtc <= now &&
                        (item.EffectiveToUtc == null || item.EffectiveToUtc > now))
                    .OrderByDescending(item => item.EffectiveFromUtc)
                    .Select(item => (decimal?)item.Amount)
                    .FirstOrDefaultAsync(cancellationToken) ?? 0;
                if (price <= 0) return Error(StatusCodes.Status400BadRequest, "PRODUCT_PRICE_NOT_AVAILABLE");
                lines.Add(new SaleDraftLine(context.CompanyId, product.Id,
                    existingLine?.ProductCode ?? product.Code,
                    existingLine?.ProductName ?? product.Name,
                    existingLine?.Unit ?? product.Unit, saleMode, requestedLine.Quantity, price,
                    piece?.Id, piece?.ExternalIdentifier,
                    piece is null ? requestedLine.PieceCount : 1,
                    requestedLine.ScaleLabelReference, requestedLine.ScaleManualOverrideId,
                    requestedLine.ScaleReadFromDevice));
            }

            var undiscountedTotal = lines.Sum(line => decimal.Round(line.Quantity * line.UnitPrice,
                2, MidpointRounding.AwayFromZero));
            if (request.DiscountAmount >= undiscountedTotal)
                return Error(StatusCodes.Status400BadRequest, "DISCOUNT_EXCEEDS_TOTAL");

            if (draft is null)
            {
                draft = new SaleDraft(context.CompanyId, context.BranchId, context.UserId, request.PriceListId, now,
                    accessor.TerminalId, accessor.TerminalId is null ? null : shift.Id, ticketSlot);
                db.SaleDrafts.Add(draft);
                // Persist the header in this transaction before a piece can reference its id.
                await db.SaveChangesAsync(cancellationToken);
            }
            foreach (var line in lines.Where(line => line.ScaleManualOverrideId is not null &&
                         draft.Lines.All(existing => existing.ScaleManualOverrideId !=
                             line.ScaleManualOverrideId)))
            {
                var grant = await db.ScaleManualOverrides.SingleOrDefaultAsync(item =>
                    item.Id == line.ScaleManualOverrideId && item.CompanyId == context.CompanyId &&
                    item.BranchId == context.BranchId && item.PosTerminalId == accessor.TerminalId &&
                    item.CashierShiftId == shift.Id && item.CashierId == context.UserId,
                    cancellationToken);
                if (grant is null || !grant.CanApply(draft.Id, line.ProductId, line.Quantity, now))
                    return Error(StatusCodes.Status409Conflict, "SCALE_OVERRIDE_INVALID");
                grant.Apply(draft.Id, line.ProductId, line.Quantity, now);
            }
            var affectedProductIds = lines.Select(line => line.ProductId)
                .Concat(draft.Lines.Select(line => line.ProductId)).Distinct().Order().ToArray();
            foreach (var productId in affectedProductIds)
                if (await StockReconciliationLease.IsLockedForUpdateAsync(db, context.CompanyId,
                        context.BranchId, productId, now, cancellationToken))
                    return Error(StatusCodes.Status409Conflict, "ARTICLE_RECONCILIATION_IN_PROGRESS");
            var oldPieceIds = draft.Lines.Where(line => line.InventoryPieceId is not null)
                .Select(line => line.InventoryPieceId!.Value).ToHashSet();
            var newPieceIds = lines.Where(line => line.InventoryPieceId is not null)
                .Select(line => line.InventoryPieceId!.Value).ToHashSet();
            foreach (var pieceId in oldPieceIds.Except(newPieceIds)
                         .Concat(newPieceIds.Except(oldPieceIds)).Order())
            {
                if (newPieceIds.Contains(pieceId))
                {
                    if (!await PieceReservationTransactions.ReserveAsync(db, requestedPieces[pieceId],
                        draft.Id, context.UserId, now, cancellationToken))
                        return Error(StatusCodes.Status409Conflict, "PIECE_ALREADY_USED");
                }
                else
                {
                    var piece = await db.InventoryPieces.AsNoTracking().SingleAsync(item =>
                        item.Id == pieceId && item.CompanyId == context.CompanyId &&
                        item.BranchId == context.BranchId, cancellationToken);
                    if (!await PieceReservationTransactions.ReleaseAsync(db, piece, draft.Id,
                        context.UserId, InventoryPieceEventKind.SaleReleased,
                        "Pieza quitada del borrador", now, cancellationToken))
                        return Error(StatusCodes.Status409Conflict, "PIECE_RESERVATION_MISSING");
                }
            }
            foreach (var productId in affectedProductIds)
            {
                var previousQuantity = draft.Lines.Where(line => line.ProductId == productId).Sum(line => line.Quantity);
                var newQuantity = lines.Where(line => line.ProductId == productId).Sum(line => line.Quantity);
                var quantityDelta = newQuantity - previousQuantity;
                var previousPieceQuantity = draft.Lines.Where(line => line.ProductId == productId &&
                    line.InventoryPieceId is not null).Sum(line => line.Quantity);
                var newPieceQuantity = lines.Where(line => line.ProductId == productId &&
                    line.InventoryPieceId is not null).Sum(line => line.Quantity);
                var pieceDelta = newPieceQuantity - previousPieceQuantity;
                if (quantityDelta == 0 && pieceDelta == 0) continue;
                var genericIncrease = quantityDelta - pieceDelta;
                var allowWithoutStock = await db.CatalogProducts.AsNoTracking()
                    .Where(product => product.CompanyId == context.CompanyId &&
                        product.Id == productId)
                    .Select(product => product.AllowSaleWithoutStock)
                    .SingleAsync(cancellationToken);

                var stock = db.BranchInventoryBalances.Where(balance => balance.CompanyId == context.CompanyId &&
                    balance.BranchId == context.BranchId && balance.ProductId == productId);
                var unlockedStock = StockReconciliationLease.Unlocked(stock, now);
                var updated = await unlockedStock.Where(balance =>
                        balance.Reserved + quantityDelta >= 0 &&
                        balance.ProtectedReserved + pieceDelta >= 0 &&
                        balance.Reserved + quantityDelta >= balance.ProtectedReserved + pieceDelta &&
                        balance.ProtectedOnHand >= balance.ProtectedReserved + pieceDelta +
                            balance.Quarantined &&
                        (genericIncrease <= 0 ||
                         allowWithoutStock && balance.ProtectedOnHand == 0 ||
                         balance.OnHand - balance.ProtectedOnHand - balance.Reserved +
                             balance.ProtectedReserved >= genericIncrease))
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(balance => balance.Reserved,
                            balance => balance.Reserved + quantityDelta)
                        .SetProperty(balance => balance.ProtectedReserved,
                            balance => balance.ProtectedReserved + pieceDelta), cancellationToken);
                if (updated == 0 && quantityDelta > 0 && pieceDelta == 0 && allowWithoutStock)
                    updated = await db.Database.ExecuteSqlInterpolatedAsync($"""
                        INSERT INTO inventory.branch_inventory
                            ("CompanyId", "BranchId", "ProductId", "OnHand", "Reserved")
                        VALUES ({context.CompanyId}, {context.BranchId}, {productId}, 0,
                            {quantityDelta})
                        ON CONFLICT ("CompanyId", "BranchId", "ProductId") DO NOTHING
                        """, cancellationToken);
                if (updated == 0)
                    return Error(StatusCodes.Status409Conflict,
                        quantityDelta > 0 || genericIncrease > 0
                            ? "INSUFFICIENT_STOCK" : "STOCK_RESERVATION_MISSING");
            }

            draft.ReplaceLines(lines, now);
            draft.SetDiscount(request.DiscountAmount, request.DiscountReason);
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return Results.Ok(ToResponse(draft));
        }
        catch (Exception exception) when (PieceReservationTransactions.IsDraftSaveConflict(exception))
        {
            return Error(StatusCodes.Status409Conflict, "SALE_DRAFT_CONFLICT");
        }
    }

    private static async Task<IResult> CancelAsync(
        string slot,
        PlatformAccessDbContext db,
        OperationalContextAccessor accessor,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        if (!TryTicketSlot(slot, out var ticketSlot))
            return Error(StatusCodes.Status400BadRequest, "INVALID_TICKET_SLOT");
        var context = accessor.Context;
        var now = timeProvider.GetUtcNow();
        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            var shift = await FindOpenShiftAsync(db, accessor, cancellationToken);
            if (shift is null) return Error(StatusCodes.Status409Conflict, "CASHIER_SHIFT_REQUIRED");
            var draft = await db.SaleDrafts.Include(item => item.Lines).SingleOrDefaultAsync(item => item.CompanyId == context.CompanyId &&
                item.BranchId == context.BranchId && item.UserId == context.UserId &&
                item.PosTerminalId == accessor.TerminalId &&
                (accessor.TerminalId == null || item.CashierShiftId == shift.Id) &&
                item.TicketSlot == ticketSlot &&
                item.Status == SaleDraftStatus.Draft, cancellationToken);
            if (draft is not null && !await SaleDraftTransactionLock.AcquireAsync(db,
                    context.CompanyId, context.BranchId, draft.Id, cancellationToken))
                return Error(StatusCodes.Status409Conflict, "SALE_DRAFT_CONFLICT");
            if (draft is null) return Results.NoContent();
            var checkout = await db.SaleCheckouts.SingleOrDefaultAsync(item =>
                item.CompanyId == context.CompanyId && item.SaleDraftId == draft.Id,
                cancellationToken);
            if (checkout is not null && checkout.Status is not (SaleCheckoutStatus.Prepared or SaleCheckoutStatus.Canceled))
                return Error(StatusCodes.Status409Conflict, "CHECKOUT_IN_PROGRESS");
            if (await HasActiveMercadoPagoOrderAsync(db, draft.Id, cancellationToken))
                return Error(StatusCodes.Status409Conflict, "MERCADO_PAGO_ORDER_ACTIVE");
            foreach (var productId in draft.Lines.Select(line => line.ProductId).Distinct().Order())
                if (await StockReconciliationLease.IsLockedForUpdateAsync(db, context.CompanyId,
                        context.BranchId, productId, now, cancellationToken))
                    return Error(StatusCodes.Status409Conflict, "ARTICLE_RECONCILIATION_IN_PROGRESS");
            foreach (var pieceId in draft.Lines.Where(line => line.InventoryPieceId is not null)
                         .Select(line => line.InventoryPieceId!.Value).Order())
            {
                var piece = await db.InventoryPieces.AsNoTracking().SingleAsync(item =>
                    item.Id == pieceId && item.CompanyId == context.CompanyId &&
                    item.BranchId == context.BranchId, cancellationToken);
                if (!await PieceReservationTransactions.ReleaseAsync(db, piece, draft.Id,
                    context.UserId, InventoryPieceEventKind.SaleReleased,
                    "Borrador cancelado", now, cancellationToken))
                    return Error(StatusCodes.Status409Conflict, "PIECE_RESERVATION_MISSING");
            }
            foreach (var group in draft.Lines.GroupBy(line => line.ProductId).OrderBy(group => group.Key))
            {
                var quantity = group.Sum(line => line.Quantity);
                var pieceQuantity = group.Where(line => line.InventoryPieceId is not null)
                    .Sum(line => line.Quantity);
                var updated = await StockReconciliationLease.Unlocked(db.BranchInventoryBalances.Where(balance =>
                        balance.CompanyId == context.CompanyId && balance.BranchId == context.BranchId &&
                        balance.ProductId == group.Key && balance.Reserved >= quantity &&
                        balance.ProtectedReserved >= pieceQuantity), now)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(balance => balance.Reserved,
                            balance => balance.Reserved - quantity)
                        .SetProperty(balance => balance.ProtectedReserved,
                            balance => balance.ProtectedReserved - pieceQuantity), cancellationToken);
                if (updated == 0)
                    return Error(StatusCodes.Status409Conflict, "STOCK_RESERVATION_MISSING");
            }
            if(checkout?.Status==SaleCheckoutStatus.Prepared)checkout.CancelPrepared(now);
            draft.Cancel(context.UserId, now);
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return Results.NoContent();
        }
        catch (Exception exception) when (PieceReservationTransactions.IsConcurrencyConflict(exception))
        {
            return Error(StatusCodes.Status409Conflict, "SALE_DRAFT_CONFLICT");
        }
    }

    private static Task<bool> HasActiveMercadoPagoOrderAsync(PlatformAccessDbContext db,
        Guid draftId, CancellationToken cancellationToken) =>
        db.PointPaymentIntents.AnyAsync(item => item.SaleDraftId == draftId &&
            (item.Status == PointPaymentStatus.Prepared || item.Status == PointPaymentStatus.Pending ||
             item.Status == PointPaymentStatus.Approved ||
             item.Status == PointPaymentStatus.NeedsReconciliation), cancellationToken);

    private static Task<CashierShift?> FindOpenShiftAsync(
        PlatformAccessDbContext db, OperationalContextAccessor accessor, CancellationToken cancellationToken)
    {
        var context = accessor.Context;
        return db.CashierShifts.SingleOrDefaultAsync(shift =>
            shift.CompanyId == context.CompanyId && shift.BranchId == context.BranchId &&
            shift.CashierId == context.UserId && shift.PosTerminalId == accessor.TerminalId &&
            shift.Status == CashierShiftStatus.Open, cancellationToken);
    }

    private static bool TryTicketSlot(string raw, out SaleTicketSlot slot)
    {
        slot = SaleTicketSlot.A;
        if (raw.Length != 1 || raw[0] is < 'A' or > 'D') return false;
        slot = (SaleTicketSlot)(raw[0] - 'A');
        return true;
    }

    private static SaleDraftResponse ToResponse(SaleDraft draft) => new(
        draft.Id, draft.TicketSlot.ToString(), draft.PriceListId, draft.UpdatedAtUtc,
        draft.DiscountAmount, draft.DiscountReason,
        draft.Lines.OrderBy(line => line.ProductName).ThenBy(line => line.PieceIdentifier)
            .Select(line => new SaleDraftLineResponse(
                line.Id, line.ProductId, line.ProductCode, line.ProductName, line.Unit,
                line.SaleMode == ProductSaleMode.Weight ? "weight" : "unit", line.Quantity, line.UnitPrice,
                line.InventoryPieceId, line.PieceIdentifier, line.PieceCount,
                line.ScaleLabelReference, line.ScaleManualOverrideId,
                line.WeightSource.ToString())).ToArray());

    private static IResult Error(int statusCode, string code) => Results.Json(
        new Carnicerias.Api.Contracts.ErrorResponse(
            new Carnicerias.Api.Contracts.ApiError(code, "No se pudo completar la solicitud", [])),
        statusCode: statusCode);

    private sealed record SaveSaleDraftRequest(Guid PriceListId, IReadOnlyList<SaveSaleDraftLineRequest> Lines,
        decimal DiscountAmount = 0, string? DiscountReason = null);
    private sealed record SaveSaleDraftLineRequest(Guid ProductId, decimal Quantity,
        Guid? InventoryPieceId = null, int? PieceCount = null, string? ScaleLabelReference = null,
        Guid? ScaleManualOverrideId = null, bool ScaleReadFromDevice = false);
    private sealed record SaleDraftResponse(Guid Id, string TicketSlot, Guid PriceListId, DateTimeOffset UpdatedAtUtc,
        decimal DiscountAmount, string? DiscountReason,
        IReadOnlyList<SaleDraftLineResponse> Lines);
    private sealed record SaleDraftLineResponse(Guid Id, Guid ProductId, string ProductCode, string ProductName,
        string Unit, string SaleMode, decimal Quantity, decimal UnitPrice,
        Guid? InventoryPieceId, string? PieceIdentifier, int? PieceCount,
        string? ScaleLabelReference, Guid? ScaleManualOverrideId, string WeightSource);
}
