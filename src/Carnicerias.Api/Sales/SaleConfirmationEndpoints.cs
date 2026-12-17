using Carnicerias.Api.Payments;
using Carnicerias.Api.Cloud;
using Carnicerias.Api.Customers;
using System.Data;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Carnicerias.Api.Contracts;
using Carnicerias.Api.Inventory;
using Carnicerias.Api.Security;
using Carnicerias.Domain.Sales;
using Carnicerias.Infrastructure;
using Carnicerias.PlatformAccess;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Carnicerias.Api.Sales;

public static class SaleConfirmationEndpoints
{
    public static IEndpointRouteBuilder MapSaleConfirmationEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/sales/drafts/{draftId:guid}/confirmation", ConfirmLegacyAsync)
            .RequireOperationalContext();
        endpoints.MapPost("/api/sales/drafts/{draftId:guid}/checkout/{checkoutId:guid}/confirmation",
            ConfirmCheckoutAsync).RequireOperationalContext();
        return endpoints;
    }

    private static Task<IResult> ConfirmLegacyAsync(Guid draftId, ConfirmSaleRequest? request,
        PlatformAccessDbContext db, OperationalContextAccessor accessor, TimeProvider timeProvider,
        CancellationToken cancellationToken) =>
        request?.CheckoutId is not null
            ? Task.FromResult(Error(StatusCodes.Status400BadRequest, "VALIDATION_ERROR"))
            : ConfirmAsync(draftId, request, db, accessor, timeProvider, cancellationToken);

    private static async Task<IResult> ConfirmCheckoutAsync(Guid draftId, Guid checkoutId,
        PlatformAccessDbContext db, OperationalContextAccessor accessor, TimeProvider timeProvider,
        CloverAccessTokenResolver tokens,CloverBridgeClient bridge,CloudTenantRequestContext cloud,HttpContext http, CancellationToken cancellationToken)
    {
        var checkout = await db.SaleCheckouts.AsNoTracking().Include(item => item.Instruments)
            .SingleOrDefaultAsync(item => item.Id == checkoutId && item.SaleDraftId == draftId &&
                item.CompanyId == accessor.Context.CompanyId && item.BranchId == accessor.Context.BranchId &&
                item.CashierId == accessor.Context.UserId && item.PosTerminalId == accessor.TerminalId,
                cancellationToken);
        if (checkout is null) return Error(StatusCodes.Status404NotFound, "CHECKOUT_NOT_FOUND");
        foreach(var instrument in checkout.Instruments.Where(x=>x.Method==PaymentMethod.Clover&&x.Status!=SaleCheckoutInstrumentStatus.Rejected&&checkout.Status!=SaleCheckoutStatus.Completed))
        {
            var verification=await CloverPaymentEndpoints.RunAsync(draftId,checkoutId,instrument.Id,"check",null,
                db,accessor,tokens,bridge,cloud,timeProvider,http,cancellationToken);
            if(verification is IStatusCodeHttpResult {StatusCode:>=400})return verification;
        }
        db.ChangeTracker.Clear();
        checkout=await db.SaleCheckouts.AsNoTracking().Include(x=>x.Instruments).SingleAsync(x=>x.Id==checkoutId,cancellationToken);
        var terms = checkout.Terms;
        var approved = checkout.Instruments.Where(item =>
            item.Status == SaleCheckoutInstrumentStatus.Approved).OrderBy(item => item.Id).ToArray();
        var request = new ConfirmSaleRequest(approved.Select(item =>
            new PaymentRequest(MethodName(item.Method), item.Amount)).ToArray(),
            terms.CustomerId, terms.AccountChargeAmount, terms.AccountChargeConfirmed,
            terms.CreditAppliedAmount, terms.DocumentType, terms.RecipientTaxStatus,
            terms.RecipientName, terms.RecipientDocumentNumber, terms.RecipientAddress,
            null, terms.FiscalCustomerId, terms.RecipientLocality, terms.RecipientProvince,
            terms.PurchaseOrderNumber, checkout.Id, approved.Select(item => item.Id).ToArray(),
            terms.RecipientEmail,terms.RecipientPhone,terms.EmailCopyRequested,terms.RecipientDocumentType);
        return await ConfirmAsync(draftId, request, db, accessor, timeProvider, cancellationToken);
    }

    private static async Task<IResult> ConfirmAsync(
        Guid draftId,
        ConfirmSaleRequest? request,
        PlatformAccessDbContext db,
        OperationalContextAccessor accessor,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        if (draftId == Guid.Empty || request?.Payments is null ||
            request.Payments.Count > (request.CheckoutId is null ? 6 : 20) ||
            request.Payments.Any(payment => payment is null) || request.CustomerId == Guid.Empty ||
            (request.CustomerId is not null && request.AccountChargeAmount <= 0 && request.CreditAppliedAmount <= 0) ||
            (request.CustomerId is null && (request.AccountChargeAmount != 0 || request.CreditAppliedAmount != 0)) ||
            request.AccountChargeAmount < 0 || request.CreditAppliedAmount < 0 ||
            request.DocumentType is null or { Length: > 32 } ||
            request.RecipientTaxStatus is null or { Length: > 32 } ||
            request.RecipientName?.Length > 200 || request.RecipientDocumentNumber?.Length > 20 ||
            request.RecipientAddress?.Length > 200 || request.RecipientLocality?.Length > 100 ||
            request.RecipientProvince?.Length > 100 || request.PurchaseOrderNumber?.Length > 80 ||
            request.FiscalCustomerId == Guid.Empty)
            return Error(StatusCodes.Status400BadRequest, "VALIDATION_ERROR");

        var tenders = new List<PaymentTender>(request.Payments.Count);
        foreach (var payment in request.Payments)
        {
            if (!TryParseMethod(payment.Method, out var method))
                return Error(StatusCodes.Status400BadRequest, "VALIDATION_ERROR");
            tenders.Add(new PaymentTender(method, payment.Amount));
        }

        var requestHash = HashPaymentRequest(tenders, request.CustomerId, request.AccountChargeAmount,
            request.CreditAppliedAmount, request);
        var context = accessor.Context;
        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable, cancellationToken);

            var existingSale = await FindSaleAsync(db, context.CompanyId, context.BranchId,
                context.UserId, accessor.TerminalId, draftId, cancellationToken);
            if (existingSale is not null)
                return ExistingSaleResult(existingSale, requestHash);

            var draft = await db.SaleDrafts.Include(item => item.Lines).SingleOrDefaultAsync(item =>
                item.CompanyId == context.CompanyId && item.BranchId == context.BranchId &&
                item.UserId == context.UserId && item.PosTerminalId == accessor.TerminalId &&
                item.Id == draftId && item.Status == SaleDraftStatus.Draft,
                cancellationToken);
            if (draft is null || draft.Lines.Count == 0)
                return Error(StatusCodes.Status409Conflict, "SALE_NOT_CONFIRMABLE");
            if (!await SaleDraftTransactionLock.AcquireAsync(db, context.CompanyId,
                    context.BranchId, draft.Id, cancellationToken))
                return Error(StatusCodes.Status409Conflict, "SALE_NOT_CONFIRMABLE");
            if (!ScaleTicketGuard.TryGetCompleteTicketKeys(
                    draft.Lines.Select(line => line.ScaleLabelReference), out var scaleTicketKeys))
                return Error(StatusCodes.Status409Conflict, "INVALID_SCALE_TICKET");
            var scaleTicketConflict = await ScaleTicketGuard.CheckAndLockAsync(db,
                context.CompanyId, context.BranchId, draft.Id, scaleTicketKeys, cancellationToken);
            if (scaleTicketConflict is not null)
                return Error(StatusCodes.Status409Conflict, scaleTicketConflict);

            var shift = await db.CashierShifts.SingleOrDefaultAsync(item =>
                item.CompanyId == context.CompanyId && item.BranchId == context.BranchId &&
                item.CashierId == context.UserId && item.PosTerminalId == accessor.TerminalId &&
                item.Status == CashierShiftStatus.Open,
                cancellationToken);
            if (shift is null) return Error(StatusCodes.Status409Conflict, "CASHIER_SHIFT_REQUIRED");
            if (accessor.TerminalId is not null && draft.CashierShiftId != shift.Id)
                return Error(StatusCodes.Status409Conflict, "SALE_NOT_CONFIRMABLE");

            SaleCheckout? checkout = null;
            if (request.CheckoutId is Guid checkoutId)
            {
                checkout = await db.SaleCheckouts.Include(item => item.Instruments)
                    .SingleOrDefaultAsync(item => item.Id == checkoutId && item.SaleDraftId == draftId &&
                        item.CompanyId == context.CompanyId && item.BranchId == context.BranchId &&
                        item.CashierId == context.UserId && item.CashierShiftId == shift.Id &&
                        item.PosTerminalId == accessor.TerminalId, cancellationToken);
                if (checkout?.Status != SaleCheckoutStatus.Ready ||
                    checkout.Total != draft.TotalAfterDiscount ||
                    checkout.DraftUpdatedAtUtc != draft.UpdatedAtUtc ||
                    checkout.CommitKey is null ||
                    !checkout.Instruments.Where(item => item.Status == SaleCheckoutInstrumentStatus.Approved)
                        .OrderBy(item => item.Id).Select(item => item.Id)
                        .SequenceEqual(request.CheckoutInstrumentIds ?? []))
                    return Error(StatusCodes.Status409Conflict, "CHECKOUT_NOT_READY");
            }
            else if (await db.SaleCheckouts.AnyAsync(item => item.CompanyId == context.CompanyId &&
                         item.SaleDraftId == draftId, cancellationToken))
                return Error(StatusCodes.Status409Conflict, "CHECKOUT_REQUIRED");

            if (draft.DiscountAmount > 0 &&
                !context.Permissions.Contains(PlatformPermissionCatalog.PosDiscountApply))
                return Error(StatusCodes.Status403Forbidden, "DISCOUNT_FORBIDDEN");
            var total = draft.TotalAfterDiscount;
            if (total <= 0) return Error(StatusCodes.Status409Conflict, "SALE_NOT_CONFIRMABLE");
            SaleDocumentChoice documentChoice;
            try
            {
                documentChoice = SaleDocumentChoice.Create(request.DocumentType, request.RecipientTaxStatus,
                    request.RecipientName, request.RecipientDocumentNumber, request.RecipientAddress, total,
                    request.RecipientLocality, request.RecipientProvince,request.RecipientEmail,request.RecipientPhone,request.EmailCopyRequested,request.RecipientDocumentType);
            }
            catch (ArgumentException)
            {
                return Error(StatusCodes.Status400BadRequest, "DOCUMENT_DETAILS_INVALID");
            }
            CustomerAccount? fiscalCustomer = null;
            if (request.FiscalCustomerId is Guid fiscalCustomerId)
            {
                if (documentChoice.Type == SaleDocumentType.NonFiscalTicket)
                    return Error(StatusCodes.Status400BadRequest, "FISCAL_CUSTOMER_MISMATCH");
                fiscalCustomer = await db.CustomerAccounts.AsNoTracking().SingleOrDefaultAsync(customer =>
                    customer.CompanyId == context.CompanyId && customer.Id == fiscalCustomerId &&
                    customer.IsActive && customer.FiscalTaxStatus != null, cancellationToken);
                if (fiscalCustomer is null || fiscalCustomer.FiscalTaxStatus != documentChoice.RecipientTaxStatus ||
                    fiscalCustomer.Name != documentChoice.RecipientName ||
                    fiscalCustomer.FiscalDocumentNumber != documentChoice.RecipientDocumentNumber ||
                    fiscalCustomer.FiscalAddress != documentChoice.RecipientAddress ||
                    fiscalCustomer.FiscalLocality != documentChoice.RecipientLocality ||
                    fiscalCustomer.FiscalProvince != documentChoice.RecipientProvince)
                    return Error(StatusCodes.Status409Conflict, "FISCAL_CUSTOMER_CHANGED");
            }
            CustomerAccount? creditCustomer = null;
            if (request.AccountChargeAmount > 0 || request.CreditAppliedAmount > 0)
            {
                if (!context.Permissions.Contains(PlatformPermissionCatalog.PosAccountCharge))
                    return Error(StatusCodes.Status403Forbidden, "ACCOUNT_CHARGE_FORBIDDEN");
                if (request.AccountChargeAmount > 0 && !request.AccountChargeConfirmed)
                    return Error(StatusCodes.Status400BadRequest, "ACCOUNT_CHARGE_CONFIRMATION_REQUIRED");
                creditCustomer = await db.CustomerAccounts.SingleOrDefaultAsync(customer =>
                    customer.CompanyId == context.CompanyId && customer.Id == request.CustomerId,
                    cancellationToken);
                if (creditCustomer?.CanChargeToAccount != true)
                    return Error(StatusCodes.Status409Conflict, "CUSTOMER_CREDIT_UNAVAILABLE");
                if (request.CreditAppliedAmount > 0)
                {
                    var receivedCredit = await db.CustomerCollectionReceipts.AsNoTracking()
                        .Where(item => item.CompanyId == context.CompanyId && item.CustomerId == request.CustomerId &&
                            !item.IsVoided)
                        .SumAsync(item => (decimal?)item.CreditAmount, cancellationToken) ?? 0;
                    var usedCredit = await db.CustomerCreditApplications.AsNoTracking()
                        .Where(item => item.CompanyId == context.CompanyId && item.CustomerId == request.CustomerId)
                        .SumAsync(item => (decimal?)item.Amount, cancellationToken) ?? 0;
                    receivedCredit += await db.ReturnCreditAsync(context.CompanyId,request.CustomerId!.Value,cancellationToken);
                    if (request.CreditAppliedAmount > receivedCredit - usedCredit)
                        return Error(StatusCodes.Status409Conflict, "CUSTOMER_CREDIT_INSUFFICIENT");
                }
            }
            PaymentSettlementResult settlement;
            try
            {
                settlement = request.AccountChargeAmount > 0 || request.CreditAppliedAmount > 0
                    ? PaymentSettlement.CalculateWithAccountCharge(total, tenders,
                        request.AccountChargeAmount, request.CreditAppliedAmount)
                    : PaymentSettlement.Calculate(total, tenders);
            }
            catch (PaymentSettlementException exception)
            {
                return PaymentError(exception.Error);
            }

            var cloverAmount=settlement.AppliedPayments.Where(x=>x.Method==PaymentMethod.Clover).Sum(x=>x.AppliedAmount);
            var cloverIntents=new List<CloverPaymentIntent>();
            if(cloverAmount>0&&checkout is null)return Error(409,"CLOVER_CHECKOUT_REQUIRED");
            if(checkout is not null)
            {
                foreach(var instrument in checkout.Instruments.Where(x=>x.Method==PaymentMethod.Clover&&x.Status==SaleCheckoutInstrumentStatus.Approved))
                {
                    var payment=await db.CloverPaymentIntents.SingleOrDefaultAsync(x=>x.Id==instrument.CloverPaymentIntentId&&
                        x.CompanyId==context.CompanyId&&x.BranchId==context.BranchId&&x.SaleDraftId==draftId&&x.SaleCheckoutId==checkout.Id&&
                        x.CheckoutInstrumentId==instrument.Id&&x.CashierId==context.UserId&&x.PosTerminalId==accessor.TerminalId&&
                        x.CashierShiftId==shift.Id&&x.Amount==instrument.Amount&&x.Status==CloverPaymentStatus.Approved&&
                        x.ConfirmedSaleId==null&&x.ProviderPaymentId!=null,cancellationToken);
                    if(payment is null)return Error(409,"CLOVER_APPROVAL_REQUIRED");cloverIntents.Add(payment);
                }
            }
            if(cloverIntents.Sum(x=>x.Amount)!=cloverAmount)return Error(409,"CLOVER_APPROVAL_REQUIRED");
            var mercadoPagoAmount = settlement.AppliedPayments
                .Where(payment => payment.Method == PaymentMethod.MercadoPago)
                .Sum(payment => payment.AppliedAmount);
            PointPaymentIntent? mercadoPagoIntent = null;
            var checkoutIntents = new List<PointPaymentIntent>();
            if (checkout is not null)
            {
                foreach (var instrument in checkout.Instruments.Where(item =>
                             item.Status == SaleCheckoutInstrumentStatus.Approved &&
                             item.Method == PaymentMethod.MercadoPago))
                {
                    if (instrument.PointPaymentIntentId is not Guid intentId)
                        return Error(StatusCodes.Status409Conflict, "MERCADO_PAGO_APPROVAL_REQUIRED");
                    var intent = await db.PointPaymentIntents.SingleOrDefaultAsync(item =>
                        item.Id == intentId && item.CheckoutInstrumentId == instrument.Id &&
                        item.CompanyId == context.CompanyId && item.BranchId == context.BranchId &&
                        item.SaleDraftId == draftId && item.CashierShiftId == shift.Id &&
                        item.CashierId == context.UserId && item.PosTerminalId == accessor.TerminalId &&
                        item.Amount == instrument.Amount && item.Status == PointPaymentStatus.Approved &&
                        item.ConfirmedSaleId == null && item.ProviderOrderId != null &&
                        item.ProviderPaymentId != null, cancellationToken);
                    if (intent is null)
                        return Error(StatusCodes.Status409Conflict, "MERCADO_PAGO_APPROVAL_REQUIRED");
                    checkoutIntents.Add(intent);
                }
                if (checkoutIntents.Sum(item => item.Amount) != mercadoPagoAmount ||
                    await db.PointPaymentIntents.AnyAsync(item => item.CompanyId == context.CompanyId &&
                        item.SaleDraftId == draftId && item.CheckoutInstrumentId == null &&
                        (item.Status == PointPaymentStatus.Prepared ||
                         item.Status == PointPaymentStatus.Pending ||
                         item.Status == PointPaymentStatus.Approved ||
                         item.Status == PointPaymentStatus.NeedsReconciliation), cancellationToken))
                    return Error(StatusCodes.Status409Conflict, "MERCADO_PAGO_ORDER_ACTIVE");
            }
            else if (mercadoPagoAmount > 0)
            {
                if (request.MercadoPagoIntentId is not Guid intentId || intentId == Guid.Empty)
                    return Error(StatusCodes.Status409Conflict, "MERCADO_PAGO_APPROVAL_REQUIRED");
                mercadoPagoIntent = await db.PointPaymentIntents.SingleOrDefaultAsync(item =>
                    item.Id == intentId && item.CompanyId == context.CompanyId &&
                    item.BranchId == context.BranchId && item.SaleDraftId == draftId &&
                    item.CashierShiftId == shift.Id && item.CashierId == context.UserId &&
                    item.PosTerminalId == accessor.TerminalId && item.Amount == mercadoPagoAmount &&
                    item.Status == PointPaymentStatus.Approved && item.ConfirmedSaleId == null &&
                    item.ProviderOrderId != null && item.ProviderPaymentId != null,
                    cancellationToken);
                if (mercadoPagoIntent is null)
                    return Error(StatusCodes.Status409Conflict, "MERCADO_PAGO_APPROVAL_REQUIRED");
            }
            else if (request.MercadoPagoIntentId is not null)
                return Error(StatusCodes.Status400BadRequest, "VALIDATION_ERROR");
            if (checkout is null && mercadoPagoAmount == 0 && await db.PointPaymentIntents.AnyAsync(item =>
                    item.CompanyId == context.CompanyId && item.SaleDraftId == draftId &&
                    (item.Status == PointPaymentStatus.Prepared || item.Status == PointPaymentStatus.Pending ||
                     item.Status == PointPaymentStatus.Approved ||
                     item.Status == PointPaymentStatus.NeedsReconciliation), cancellationToken))
                return Error(StatusCodes.Status409Conflict, "MERCADO_PAGO_ORDER_ACTIVE");

            var now = timeProvider.GetUtcNow();
            foreach (var productId in draft.Lines.Select(line => line.ProductId).Distinct().Order())
                if (await StockReconciliationLease.IsLockedForUpdateAsync(db, context.CompanyId,
                        context.BranchId, productId, now, cancellationToken))
                    return Error(StatusCodes.Status409Conflict, "ARTICLE_RECONCILIATION_IN_PROGRESS");
            foreach (var pieceId in draft.Lines.Where(line => line.InventoryPieceId is not null)
                         .Select(line => line.InventoryPieceId!.Value).Order())
            {
                if (await db.ActiveInventoryPieceSaleLines().AnyAsync(line => line.InventoryPieceId == pieceId, cancellationToken))
                    return Error(StatusCodes.Status409Conflict, "PIECE_ALREADY_USED");
                var piece = await db.InventoryPieces.AsNoTracking().SingleOrDefaultAsync(item =>
                    item.Id == pieceId && item.CompanyId == context.CompanyId &&
                    item.BranchId == context.BranchId, cancellationToken);
                if (piece is null || !await PieceReservationTransactions.SellAsync(db, piece,
                    draft.Id, context.UserId, now, cancellationToken))
                    return Error(StatusCodes.Status409Conflict, "PIECE_RESERVATION_MISSING");
            }
            var sale = new ConfirmedSale(context.CompanyId, context.BranchId, context.UserId,
                shift.Id, draft.Id, draft.PriceListId, total, requestHash, now, accessor.TerminalId,
                request.CustomerId, request.AccountChargeAmount, creditCustomer?.Code, creditCustomer?.Name,
                request.CreditAppliedAmount, draft.DiscountAmount, draft.DiscountReason, documentChoice,
                fiscalCustomer?.Id, fiscalCustomer?.Code, request.PurchaseOrderNumber);
            foreach(var intent in cloverIntents)intent.ApplyToSale(sale.Id,now);
            mercadoPagoIntent?.ApplyToSale(sale.Id);
            foreach (var intent in checkoutIntents) intent.ApplyToSale(sale.Id);
            sale.Lines.AddRange(draft.Lines.Select(line => new ConfirmedSaleLine(
                context.CompanyId, line.ProductId, line.ProductCode, line.ProductName, line.Unit,
                line.SaleMode, line.Quantity, line.UnitPrice, line.InventoryPieceId, line.PieceIdentifier,
                line.PieceCount, line.ScaleLabelReference, line.ScaleManualOverrideId,
                line.WeightSource)));
            var productIds = sale.Lines.Select(line => line.ProductId).Distinct().ToArray();
            var taxRules = await db.ProductTaxRules.AsNoTracking()
                .Where(rule => rule.CompanyId == context.CompanyId && productIds.Contains(rule.ProductId) &&
                    rule.EffectiveFromUtc <= now && (rule.EffectiveToUtc == null || rule.EffectiveToUtc > now))
                .ToDictionaryAsync(rule => rule.ProductId, cancellationToken);
            var calculated = SaleAmountCalculator.Calculate(sale.Lines.Select(line =>
            {
                taxRules.TryGetValue(line.ProductId, out var rule);
                return new SaleAmountInput(line.Id, line.Quantity, line.UnitPrice, 0m,
                    rule?.Treatment ?? SaleTaxTreatment.NotTaxed, rule?.RatePercent ?? 0m);
            }).ToArray(), draft.DiscountAmount);
            if (calculated.Total != total)
                throw new InvalidOperationException("The fiscal amount snapshot does not reconcile with the sale.");
            var amounts = calculated.Lines.ToDictionary(line => line.LineId);
            foreach (var line in sale.Lines)
            {
                taxRules.TryGetValue(line.ProductId, out var rule);
                line.SetAmountSnapshot(amounts[line.Id], rule);
            }
            sale.Payments.AddRange(settlement.AppliedPayments.Select((payment, index) => new SalePayment(
                payment.Method, payment.TenderedAmount, payment.AppliedAmount,
                request.CheckoutInstrumentIds is { Count: > 0 }
                    ? request.CheckoutInstrumentIds[index] : null)));
            db.ConfirmedSales.Add(sale);
            if (request.CustomerId is Guid customerId && request.AccountChargeAmount > 0)
                db.CustomerSaleCharges.Add(new CustomerSaleCharge(context.CompanyId, context.BranchId,
                    customerId, sale.Id, context.UserId, shift.Id, request.AccountChargeAmount, now));
            if (request.CustomerId is Guid creditCustomerId && request.CreditAppliedAmount > 0)
                db.CustomerCreditApplications.Add(new CustomerCreditApplication(context.CompanyId,
                    context.BranchId, creditCustomerId, sale.Id, context.UserId, shift.Id,
                    request.CreditAppliedAmount, now));

            foreach (var group in draft.Lines.GroupBy(line => line.ProductId).OrderBy(group => group.Key))
            {
                var quantity = group.Sum(line => line.Quantity);
                var pieceQuantity = group.Where(line => line.InventoryPieceId is not null)
                    .Sum(line => line.Quantity);
                var changed = await StockReconciliationLease.Unlocked(db.BranchInventoryBalances.Where(balance =>
                        balance.CompanyId == context.CompanyId && balance.BranchId == context.BranchId &&
                        balance.ProductId == group.Key && balance.Reserved >= quantity &&
                        balance.ProtectedReserved >= pieceQuantity &&
                        balance.Reserved - balance.ProtectedReserved >= quantity - pieceQuantity &&
                        balance.ProtectedOnHand - pieceQuantity >= balance.Quarantined), now)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(balance => balance.OnHand, balance => balance.OnHand - quantity)
                        .SetProperty(balance => balance.Reserved, balance => balance.Reserved - quantity)
                        .SetProperty(balance => balance.ProtectedOnHand,
                            balance => balance.ProtectedOnHand - pieceQuantity)
                        .SetProperty(balance => balance.ProtectedReserved,
                            balance => balance.ProtectedReserved - pieceQuantity),
                        cancellationToken);
                if (changed == 0)
                    return Error(StatusCodes.Status409Conflict, "STOCK_RESERVATION_MISSING");

                db.InventoryMovements.Add(new InventoryMovement(
                    context.CompanyId, context.BranchId, group.Key, context.UserId,
                    Guid.NewGuid(), InventoryMovementKind.Sale, -quantity,
                    $"Egreso por venta {sale.Id:N}", now));
            }

            for (var paymentIndex = 0; paymentIndex < settlement.AppliedPayments.Count; paymentIndex++)
            {
                var payment = settlement.AppliedPayments[paymentIndex];
                var amount = payment.Method == PaymentMethod.Cash
                    ? payment.TenderedAmount
                    : payment.AppliedAmount;
                db.CashLedgerMovements.Add(new CashLedgerMovement(
                    context.CompanyId, context.BranchId, shift.Id, context.UserId,
                    request.CheckoutInstrumentIds is { Count: > 0 }
                        ? request.CheckoutInstrumentIds[paymentIndex] : Guid.NewGuid(),
                    payment.Method, CashLedgerMovementKind.SalePayment,
                    amount, now, sale.Id, accessor.TerminalId));
            }
            if (settlement.ChangeAmount > 0)
                db.CashLedgerMovements.Add(new CashLedgerMovement(
                    context.CompanyId, context.BranchId, shift.Id, context.UserId,
                    Guid.NewGuid(), PaymentMethod.Cash, CashLedgerMovementKind.Change,
                    -settlement.ChangeAmount, now, sale.Id, accessor.TerminalId));

            draft.Confirm(sale.Id, now);
            checkout?.Complete(sale.Id, now);
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return Results.Created($"/api/sales/{sale.Id}", ToResponse(sale, settlement.ChangeAmount));
        }
        catch (Exception exception) when (IsConcurrentConfirmation(exception))
        {
            db.ChangeTracker.Clear();
            var existingSale = await FindSaleAsync(db, context.CompanyId, context.BranchId,
                context.UserId, accessor.TerminalId, draftId, cancellationToken);
            return existingSale is null
                ? Error(StatusCodes.Status409Conflict, "SALE_CONFIRMATION_CONFLICT")
                : ExistingSaleResult(existingSale, requestHash);
        }
    }

    private static async Task<ConfirmedSale?> FindSaleAsync(
        PlatformAccessDbContext db, Guid companyId, Guid branchId, Guid cashierId, Guid? terminalId,
        Guid draftId, CancellationToken cancellationToken) =>
        await db.ConfirmedSales.AsNoTracking().Include(sale => sale.Lines).Include(sale => sale.Payments)
            .SingleOrDefaultAsync(sale => sale.CompanyId == companyId && sale.BranchId == branchId &&
                sale.CashierId == cashierId && sale.PosTerminalId == terminalId &&
                sale.SourceDraftId == draftId,
                cancellationToken);

    private static IResult ExistingSaleResult(ConfirmedSale sale, string requestHash) =>
        string.Equals(sale.PaymentRequestHash, requestHash, StringComparison.Ordinal)
            ? Results.Ok(ToResponse(sale, sale.Payments.Where(payment => payment.Method == PaymentMethod.Cash)
                .Sum(payment => payment.TenderedAmount - payment.AppliedAmount)))
            : Error(StatusCodes.Status409Conflict, "IDEMPOTENCY_CONFLICT");

    private static string HashPaymentRequest(IEnumerable<PaymentTender> tenders, Guid? customerId,
        decimal accountCharge, decimal creditApplied, ConfirmSaleRequest request)
    {
        var canonical = string.Join('|', tenders.OrderBy(tender => tender.Method)
            .Select(tender => $"{(int)tender.Method}:{tender.TenderedAmount.ToString("0.00", CultureInfo.InvariantCulture)}"));
        if (customerId is not null)
        {
            canonical += $"|account:{customerId.Value:N}:{accountCharge.ToString("0.00", CultureInfo.InvariantCulture)}";
            if (creditApplied > 0)
                canonical += $":{creditApplied.ToString("0.00", CultureInfo.InvariantCulture)}";
        }
        if (request.DocumentType != "nonFiscalTicket" || request.RecipientTaxStatus != "finalConsumer")
        {
            // Length-independent field encoding prevents delimiter collisions in the idempotency fingerprint.
            static string Encode(string? value) => Convert.ToBase64String(Encoding.UTF8.GetBytes(value ?? ""));
            canonical += $"|document:{Encode(request.DocumentType)}:{Encode(request.RecipientTaxStatus)}";
            if (request.DocumentType != "nonFiscalTicket")
                canonical += $":{Encode(request.RecipientName)}:{Encode(request.RecipientDocumentNumber)}:{Encode(request.RecipientAddress)}";
        }
        if (request.MercadoPagoIntentId is Guid mercadoPagoIntentId)
            canonical += $"|mercadoPago:{mercadoPagoIntentId:N}";
        if (request.CheckoutId is Guid checkoutId)
            canonical += $"|checkout:{checkoutId:N}:" + string.Join(',',
                request.CheckoutInstrumentIds?.Select(id => id.ToString("N")) ?? []);
        if (request.FiscalCustomerId is Guid fiscalCustomerId)
            canonical += $"|fiscalCustomer:{fiscalCustomerId:N}";
        if (request.PurchaseOrderNumber is not null || request.RecipientLocality is not null ||
            request.RecipientProvince is not null)
        {
            static string EncodeCommercial(string? value) =>
                Convert.ToBase64String(Encoding.UTF8.GetBytes(value ?? ""));
            canonical += $"|commercial:{EncodeCommercial(request.PurchaseOrderNumber)}:" +
                $"{EncodeCommercial(request.RecipientLocality)}:{EncodeCommercial(request.RecipientProvince)}";
        }
        if(request.RecipientEmail is not null||request.RecipientPhone is not null||request.EmailCopyRequested||request.RecipientDocumentType is not null){
            var contact=System.Text.Json.JsonSerializer.Serialize(new{request.RecipientEmail,request.RecipientPhone,request.EmailCopyRequested,request.RecipientDocumentType});
            canonical+="|contact:"+Convert.ToBase64String(Encoding.UTF8.GetBytes(contact));
        }
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonical)));
    }

    private static bool TryParseMethod(string? value, out PaymentMethod method)
    {
        method = value?.Trim().ToLowerInvariant() switch
        {
            "cash" => PaymentMethod.Cash,
            "debit" => PaymentMethod.Debit,
            "credit" => PaymentMethod.Credit,
            "transfer" => PaymentMethod.Transfer,
            "clover" => PaymentMethod.Clover, "mercadopago" => PaymentMethod.MercadoPago,
            "cheque" => PaymentMethod.Cheque,
            _ => (PaymentMethod)(-1)
        };
        return Enum.IsDefined(method);
    }

    private static bool IsConcurrentConfirmation(Exception exception)
    {
        for (var current = exception; current is not null; current = current.InnerException!)
            if (current is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation or
                PostgresErrorCodes.SerializationFailure or PostgresErrorCodes.DeadlockDetected })
                return true;
        return false;
    }

    private static SaleConfirmationResponse ToResponse(ConfirmedSale sale, decimal change) => new(
        sale.Id, sale.Total, change, sale.ConfirmedAtUtc, sale.CustomerId, sale.AccountChargeAmount,
        sale.CreditAppliedAmount, sale.DiscountAmount, sale.DiscountReason,
        sale.CustomerCode, sale.CustomerName, sale.FiscalCustomerId, sale.FiscalCustomerCode,
        sale.PurchaseOrderNumber,
        DocumentTypeName(sale.DocumentType), RecipientTaxStatusName(sale.RecipientTaxStatus),
        sale.RecipientName, sale.RecipientLocality, sale.RecipientProvince,
        sale.Lines.OrderBy(line => line.ProductName).ThenBy(line => line.PieceIdentifier)
            .Select(line => new SaleConfirmationLineResponse(
                line.ProductCode, line.ProductName, line.Unit, line.Quantity, line.UnitPrice,
                line.LineTotal, line.PieceIdentifier, line.PieceCount, line.NetAfterDiscount,
                line.TaxableBase, line.TaxAmount, line.TaxRatePercent,
                TaxTreatmentName(line.TaxTreatment), line.ScaleLabelReference)).ToArray(),
        sale.Payments.Select(payment => new SaleConfirmationPaymentResponse(
            MethodName(payment.Method), payment.TenderedAmount, payment.AppliedAmount)).ToArray(),
        sale.RecipientEmail,sale.RecipientPhone,sale.EmailCopyRequested,sale.RecipientDocumentType);

    private static string MethodName(PaymentMethod method) => method switch
    {
        PaymentMethod.Cash => "cash",
        PaymentMethod.Debit => "debit",
        PaymentMethod.Credit => "credit",
        PaymentMethod.Transfer => "transfer",
        PaymentMethod.Clover => "clover",
        PaymentMethod.MercadoPago => "mercadoPago",
        PaymentMethod.Cheque => "cheque",
        _ => throw new ArgumentOutOfRangeException(nameof(method))
    };

    private static string DocumentTypeName(SaleDocumentType type) => type switch
    {
        SaleDocumentType.NonFiscalTicket => "nonFiscalTicket",
        SaleDocumentType.FiscalTicket => "fiscalTicket",
        SaleDocumentType.ElectronicInvoice => "electronicInvoice",
        _ => throw new ArgumentOutOfRangeException(nameof(type))
    };

    private static string RecipientTaxStatusName(SaleRecipientTaxStatus status) => status switch
    {
        SaleRecipientTaxStatus.FinalConsumer => "finalConsumer",
        SaleRecipientTaxStatus.Registered => "registered",
        SaleRecipientTaxStatus.SmallTaxpayer => "smallTaxpayer",
        SaleRecipientTaxStatus.Exempt => "exempt",
        _ => throw new ArgumentOutOfRangeException(nameof(status))
    };

    private static string? TaxTreatmentName(SaleTaxTreatment? treatment) => treatment switch
    {
        SaleTaxTreatment.Taxed => "taxed",
        SaleTaxTreatment.Exempt => "exempt",
        SaleTaxTreatment.NotTaxed => "notTaxed",
        null => null,
        _ => throw new ArgumentOutOfRangeException(nameof(treatment))
    };

    private static IResult PaymentError(PaymentSettlementError error) => error switch
    {
        PaymentSettlementError.AmountPending => Error(StatusCodes.Status400BadRequest, "PAYMENT_TOTAL_MISMATCH"),
        PaymentSettlementError.NonCashOverpayment => Error(StatusCodes.Status400BadRequest, "INVALID_CHANGE"),
        PaymentSettlementError.DuplicateMethod => Error(StatusCodes.Status400BadRequest, "VALIDATION_ERROR"),
        _ => Error(StatusCodes.Status400BadRequest, "VALIDATION_ERROR")
    };

    private static IResult Error(int statusCode, string code) => Results.Json(
        new ErrorResponse(new ApiError(code, "No se pudo completar la solicitud", [])), statusCode: statusCode);

    private sealed record ConfirmSaleRequest(IReadOnlyList<PaymentRequest>? Payments, Guid? CustomerId = null,
        decimal AccountChargeAmount = 0, bool AccountChargeConfirmed = false,
        decimal CreditAppliedAmount = 0, string DocumentType = "nonFiscalTicket",
        string RecipientTaxStatus = "finalConsumer", string? RecipientName = null,
        string? RecipientDocumentNumber = null, string? RecipientAddress = null,
        Guid? MercadoPagoIntentId = null, Guid? FiscalCustomerId = null,
        string? RecipientLocality = null, string? RecipientProvince = null,
        string? PurchaseOrderNumber = null, Guid? CheckoutId = null,
        IReadOnlyList<Guid>? CheckoutInstrumentIds = null,string? RecipientEmail=null,string? RecipientPhone=null,
        bool EmailCopyRequested=false,string? RecipientDocumentType=null);
    private sealed record PaymentRequest(string? Method, decimal Amount);
    private sealed record SaleConfirmationResponse(Guid Id, decimal Total, decimal ChangeAmount,
        DateTimeOffset ConfirmedAtUtc, Guid? CustomerId, decimal AccountChargeAmount,
        decimal CreditAppliedAmount, decimal DiscountAmount, string? DiscountReason,
        string? CustomerCode, string? CustomerName, Guid? FiscalCustomerId,
        string? FiscalCustomerCode, string? PurchaseOrderNumber,
        string DocumentType, string RecipientTaxStatus, string? RecipientName,
        string? RecipientLocality, string? RecipientProvince,
        IReadOnlyList<SaleConfirmationLineResponse> Lines,
        IReadOnlyList<SaleConfirmationPaymentResponse> Payments,string? RecipientEmail,string? RecipientPhone,
        bool EmailCopyRequested,string? RecipientDocumentType);
    private sealed record SaleConfirmationLineResponse(string Code, string Name, string Unit,
        decimal Quantity, decimal UnitPrice, decimal LineTotal, string? PieceIdentifier,
        int? PieceCount,
        decimal? NetAfterDiscount, decimal? TaxableBase, decimal? TaxAmount,
        decimal? TaxRatePercent, string? TaxTreatment, string? ScaleLabelReference);
    private sealed record SaleConfirmationPaymentResponse(string Method, decimal TenderedAmount, decimal AppliedAmount);
}
