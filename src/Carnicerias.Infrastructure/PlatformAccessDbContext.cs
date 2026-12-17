using Carnicerias.PlatformAccess;
using Microsoft.EntityFrameworkCore;

namespace Carnicerias.Infrastructure;

public sealed class PlatformAccessDbContext(DbContextOptions<PlatformAccessDbContext> options)
    : DbContext(options)
{
    public DbSet<UserIdentity> Users => Set<UserIdentity>();

    public DbSet<Role> Roles => Set<Role>();

    public DbSet<PermissionDefinition> Permissions => Set<PermissionDefinition>();

    public DbSet<RoleCapability> RolePermissions => Set<RoleCapability>();
    public DbSet<CompanyRolePermissionOverride> CompanyRolePermissionOverrides =>
        Set<CompanyRolePermissionOverride>();

    public DbSet<UserAssignment> UserAssignments => Set<UserAssignment>();

    public DbSet<Company> Companies => Set<Company>();
    public DbSet<CompanyPresentation> CompanyPresentations => Set<CompanyPresentation>();

    public DbSet<Branch> Branches => Set<Branch>();

    public DbSet<BranchCentralConnection> BranchCentralConnections => Set<BranchCentralConnection>();

    public DbSet<BranchCentralConnectionEvent> BranchCentralConnectionEvents => Set<BranchCentralConnectionEvent>();

    public DbSet<PosTerminal> PosTerminals => Set<PosTerminal>();
    public DbSet<BranchDevice> BranchDevices => Set<BranchDevice>();

    public DbSet<ArcaRegistrySettings> ArcaRegistrySettings => Set<ArcaRegistrySettings>();

    public DbSet<ArcaCompanySettings> ArcaCompanySettings => Set<ArcaCompanySettings>();
    public DbSet<MercadoPagoGatewaySettings> MercadoPagoGatewaySettings => Set<MercadoPagoGatewaySettings>();
    public DbSet<MercadoPagoRegisterSettings> MercadoPagoRegisterSettings => Set<MercadoPagoRegisterSettings>();
    public DbSet<CloverPaymentIntent> CloverPaymentIntents => Set<CloverPaymentIntent>();
    public DbSet<CloverRegisterSettings> CloverRegisterSettings => Set<CloverRegisterSettings>();

    public DbSet<CloverGatewaySettings> CloverGatewaySettings => Set<CloverGatewaySettings>();
    public DbSet<CloverOAuthAttempt> CloverOAuthAttempts => Set<CloverOAuthAttempt>();

    public DbSet<UserSession> Sessions => Set<UserSession>();

    public DbSet<PriceList> PriceLists => Set<PriceList>();
    public DbSet<PaymentCardBrand> PaymentCardBrands => Set<PaymentCardBrand>();
    public DbSet<PaymentProcessor> PaymentProcessors => Set<PaymentProcessor>();
    public DbSet<FinancialInstitution> FinancialInstitutions => Set<FinancialInstitution>();
    public DbSet<PaymentWallet> PaymentWallets => Set<PaymentWallet>();

    public DbSet<CustomerAccount> CustomerAccounts => Set<CustomerAccount>();

    public DbSet<CustomerSaleCharge> CustomerSaleCharges => Set<CustomerSaleCharge>();

    public DbSet<CustomerCollectionReceipt> CustomerCollectionReceipts => Set<CustomerCollectionReceipt>();
    public DbSet<CustomerCollectionPayment> CustomerCollectionPayments => Set<CustomerCollectionPayment>();

    public DbSet<CustomerCollectionAllocation> CustomerCollectionAllocations => Set<CustomerCollectionAllocation>();

    public DbSet<CustomerCollectionCorrection> CustomerCollectionCorrections => Set<CustomerCollectionCorrection>();

    public DbSet<CustomerCreditApplication> CustomerCreditApplications => Set<CustomerCreditApplication>();

    public DbSet<BranchPriceList> BranchPriceLists => Set<BranchPriceList>();

    public DbSet<ProductCategory> ProductCategories => Set<ProductCategory>();

    public DbSet<Supplier> Suppliers => Set<Supplier>();

    public DbSet<CatalogProduct> CatalogProducts => Set<CatalogProduct>();

    public DbSet<ProductCode> ProductCodes => Set<ProductCode>();

    public DbSet<ProductPrice> ProductPrices => Set<ProductPrice>();

    public DbSet<ProductCostVersion> ProductCostVersions => Set<ProductCostVersion>();

    public DbSet<AdminImportOperation> AdminImportOperations => Set<AdminImportOperation>();

    public DbSet<ProductTaxRule> ProductTaxRules => Set<ProductTaxRule>();

    public DbSet<TaxCatalogEntry> TaxCatalogEntries => Set<TaxCatalogEntry>();

    public DbSet<OtherTaxAssignment> OtherTaxAssignments => Set<OtherTaxAssignment>();

    public DbSet<SaleDraft> SaleDrafts => Set<SaleDraft>();
    public DbSet<ScaleManualOverride> ScaleManualOverrides => Set<ScaleManualOverride>();

    public DbSet<BranchInventoryBalance> BranchInventoryBalances => Set<BranchInventoryBalance>();

    public DbSet<InventoryMovement> InventoryMovements => Set<InventoryMovement>();

    public DbSet<InventoryReceipt> InventoryReceipts => Set<InventoryReceipt>();
    public DbSet<InventoryReceiptPackageRead> InventoryReceiptPackageReads => Set<InventoryReceiptPackageRead>();
    public DbSet<InventoryReceiptLine> InventoryReceiptLines => Set<InventoryReceiptLine>();
    public DbSet<InventoryTransfer> InventoryTransfers => Set<InventoryTransfer>();
    public DbSet<InventoryTransferLine> InventoryTransferLines => Set<InventoryTransferLine>();
    public DbSet<InventoryTransferReceipt> InventoryTransferReceipts => Set<InventoryTransferReceipt>();
    public DbSet<InventoryTransferReceiptLine> InventoryTransferReceiptLines => Set<InventoryTransferReceiptLine>();
    public DbSet<PhysicalStockCount> PhysicalStockCounts => Set<PhysicalStockCount>();
    public DbSet<PhysicalStockCountLine> PhysicalStockCountLines => Set<PhysicalStockCountLine>();
    public DbSet<ProductionClassifier> ProductionClassifiers => Set<ProductionClassifier>();
    public DbSet<ProductionOrder> ProductionOrders => Set<ProductionOrder>();
    public DbSet<ProductionMaterialLine> ProductionMaterialLines => Set<ProductionMaterialLine>();

    public DbSet<BarcodeProfile> BarcodeProfiles => Set<BarcodeProfile>();

    public DbSet<InventoryPiece> InventoryPieces => Set<InventoryPiece>();
    public DbSet<InventoryPieceStateEvent> InventoryPieceStateEvents => Set<InventoryPieceStateEvent>();

    public DbSet<CashierShift> CashierShifts => Set<CashierShift>();
    public DbSet<ShiftClosingReport> ShiftClosingReports => Set<ShiftClosingReport>();
    public DbSet<InventoryReceiptPieceRead> InventoryReceiptPieceReads => Set<InventoryReceiptPieceRead>();

    public DbSet<ConfirmedSale> ConfirmedSales => Set<ConfirmedSale>();

    public DbSet<CustomerSaleReturnCredit> CustomerSaleReturnCredits => Set<CustomerSaleReturnCredit>();
    public DbSet<SaleReturn> SaleReturns => Set<SaleReturn>();
    public DbSet<SaleReturnLine> SaleReturnLines => Set<SaleReturnLine>();
    public DbSet<SaleReturnRefund> SaleReturnRefunds => Set<SaleReturnRefund>();
    public DbSet<FiscalDocument> FiscalDocuments => Set<FiscalDocument>();
    public DbSet<FiscalDocumentSnapshot> FiscalDocumentSnapshots => Set<FiscalDocumentSnapshot>();
    public DbSet<FiscalDocumentVatLine> FiscalDocumentVatLines => Set<FiscalDocumentVatLine>();

    public DbSet<ConfirmedSaleLine> ConfirmedSaleLines => Set<ConfirmedSaleLine>();

    public DbSet<SalePayment> SalePayments => Set<SalePayment>();

    public DbSet<SaleCheckout> SaleCheckouts => Set<SaleCheckout>();
    public DbSet<SaleCheckoutInstrument> SaleCheckoutInstruments => Set<SaleCheckoutInstrument>();
    public DbSet<SaleCheckoutEvent> SaleCheckoutEvents => Set<SaleCheckoutEvent>();

    public DbSet<PointPaymentIntent> PointPaymentIntents => Set<PointPaymentIntent>();

    public DbSet<CashLedgerMovement> CashLedgerMovements => Set<CashLedgerMovement>();
    public DbSet<CashWithdrawalRequest> CashWithdrawalRequests => Set<CashWithdrawalRequest>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("platform_access");

        modelBuilder.Entity<PaymentCardBrand>(entity =>
        {
            entity.ToTable("card_brands", "payment_config");
            entity.HasKey(item => item.Code);
            entity.Property(item => item.Code).HasMaxLength(40);
            entity.Property(item => item.Name).HasMaxLength(100).IsRequired();
            entity.HasIndex(item => item.Name).IsUnique();
        });
        modelBuilder.Entity<PaymentProcessor>(entity =>
        {
            entity.ToTable("payment_processors", "payment_config");
            entity.HasKey(item => item.Code);
            entity.Property(item => item.Code).HasMaxLength(40);
            entity.Property(item => item.Name).HasMaxLength(100).IsRequired();
            entity.HasIndex(item => item.Name).IsUnique();
        });
        modelBuilder.Entity<FinancialInstitution>(entity =>
        {
            entity.ToTable("financial_institutions", "payment_config");
            entity.HasKey(item => item.Code);
            entity.Property(item => item.Code).HasMaxLength(40);
            entity.Property(item => item.Name).HasMaxLength(100).IsRequired();
            entity.HasIndex(item => item.Name).IsUnique();
        });
        modelBuilder.Entity<PaymentWallet>(entity =>
        {
            entity.ToTable("digital_wallets", "payment_config");
            entity.HasKey(item => item.Code);
            entity.Property(item => item.Code).HasMaxLength(40);
            entity.Property(item => item.Name).HasMaxLength(100).IsRequired();
            entity.HasIndex(item => item.Name).IsUnique();
        });

        modelBuilder.Entity<UserIdentity>(entity =>
        {
            entity.ToTable("users", table => table.HasCheckConstraint(
                "CK_users_account_scope",
                "(\"IsManufacturer\" = TRUE AND \"CompanyId\" IS NULL) OR (\"IsManufacturer\" = FALSE AND \"CompanyId\" IS NOT NULL)"));
            entity.HasKey(user => user.Id);
            entity.Property(user => user.Username).HasMaxLength(100).IsRequired();
            entity.Property(user => user.UsernameNormalized).HasMaxLength(100).IsRequired();
            entity.Property(user => user.Email).HasMaxLength(320).IsRequired();
            entity.Property(user => user.EmailNormalized).HasMaxLength(320).IsRequired();
            entity.Property(user => user.PasswordHash).HasMaxLength(512).IsRequired();
            entity.Property(user => user.WithdrawalPinHash).HasMaxLength(512);
            entity.HasOne<Company>().WithMany().HasForeignKey(user => user.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(user => new { user.CompanyId, user.UsernameNormalized }).IsUnique()
                .HasFilter("\"IsManufacturer\" = FALSE");
            entity.HasIndex(user => new { user.CompanyId, user.EmailNormalized }).IsUnique()
                .HasFilter("\"IsManufacturer\" = FALSE");
            entity.HasIndex(user => user.UsernameNormalized).IsUnique()
                .HasDatabaseName("IX_users_manufacturer_username")
                .HasFilter("\"IsManufacturer\" = TRUE");
            entity.HasIndex(user => user.EmailNormalized).IsUnique()
                .HasDatabaseName("IX_users_manufacturer_email")
                .HasFilter("\"IsManufacturer\" = TRUE");
        });

        modelBuilder.Entity<Role>(entity =>
        {
            entity.ToTable("roles");
            entity.HasKey(role => role.Id);
            entity.Property(role => role.Code).HasMaxLength(100).IsRequired();
            entity.Property(role => role.Name).HasMaxLength(160).IsRequired();
            entity.HasIndex(role => role.Code).IsUnique();
        });

        modelBuilder.Entity<PermissionDefinition>(entity =>
        {
            entity.ToTable("permissions");
            entity.HasKey(permission => permission.Id);
            entity.Property(permission => permission.Code).HasMaxLength(160).IsRequired();
            entity.Property(permission => permission.Description).HasMaxLength(300).IsRequired();
            entity.HasIndex(permission => permission.Code).IsUnique();
        });

        modelBuilder.Entity<RoleCapability>(entity =>
        {
            entity.ToTable("role_permissions");
            entity.HasKey(link => new { link.RoleId, link.PermissionId });
            entity.HasOne<Role>().WithMany().HasForeignKey(link => link.RoleId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<PermissionDefinition>().WithMany().HasForeignKey(link => link.PermissionId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<CompanyRolePermissionOverride>(entity =>
        {
            entity.ToTable("company_role_permission_overrides");
            entity.HasKey(item => new { item.CompanyId, item.RoleId, item.PermissionId });
            entity.HasOne<Company>().WithMany().HasForeignKey(item => item.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Role>().WithMany().HasForeignKey(item => item.RoleId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<PermissionDefinition>().WithMany().HasForeignKey(item => item.PermissionId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UserIdentity>().WithMany().HasForeignKey(item => item.UpdatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(item => new { item.CompanyId, item.PermissionId });
        });

        modelBuilder.Entity<Company>(entity =>
        {
            entity.ToTable("companies");
            entity.HasKey(company => company.Id);
            entity.Property(company => company.Name).HasMaxLength(200).IsRequired();
            entity.Property(company => company.Code).HasMaxLength(40).IsRequired();
            entity.HasIndex(company => company.Name).IsUnique();
            entity.HasIndex(company => company.Code).IsUnique();
        });

        modelBuilder.Entity<Branch>(entity =>
        {
            entity.ToTable("branches");
            entity.HasKey(branch => branch.Id);
            entity.Property(branch => branch.Name).HasMaxLength(200).IsRequired();
            entity.HasAlternateKey(branch => new { branch.CompanyId, branch.Id });
            entity.HasIndex(branch => new { branch.CompanyId, branch.Name }).IsUnique();
            entity.HasOne<Company>().WithMany().HasForeignKey(branch => branch.CompanyId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<BranchCentralConnection>(entity =>
        {
            entity.ToTable("branch_central_connections");
            entity.HasKey(connection => connection.BranchId);
            entity.HasIndex(connection => connection.InstallationId).IsUnique();
            entity.Property(connection => connection.DestinationUrl).HasMaxLength(2048).IsRequired();
            entity.Property(connection => connection.CredentialSha256).HasMaxLength(64);
            entity.Property(connection => connection.PreviousCredentialSha256).HasMaxLength(64);
            entity.Property(connection => connection.Revision).IsConcurrencyToken();
            entity.HasOne<Branch>().WithOne()
                .HasForeignKey<BranchCentralConnection>(connection =>
                    new { connection.CompanyId, connection.BranchId })
                .HasPrincipalKey<Branch>(branch => new { branch.CompanyId, branch.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UserIdentity>().WithMany()
                .HasForeignKey(connection => connection.UpdatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<BranchCentralConnectionEvent>(entity =>
        {
            entity.ToTable("branch_central_connection_events");
            entity.HasKey(entry => entry.Id);
            entity.Property(entry => entry.Action).HasConversion<string>().HasMaxLength(40).IsRequired();
            entity.HasIndex(entry => new { entry.CompanyId, entry.BranchId, entry.AtUtc });
            entity.HasOne<Branch>().WithMany()
                .HasForeignKey(entry => new { entry.CompanyId, entry.BranchId })
                .HasPrincipalKey(branch => new { branch.CompanyId, branch.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UserIdentity>().WithMany()
                .HasForeignKey(entry => entry.ActorUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<PosTerminal>(entity =>
        {
            entity.ToTable("pos_terminals");
            entity.HasKey(terminal => terminal.Id);
            entity.HasAlternateKey(terminal => new { terminal.CompanyId, terminal.BranchId, terminal.Id });
            entity.Property(terminal => terminal.Name).HasMaxLength(120).IsRequired();
            entity.Property(terminal => terminal.CredentialHash).HasMaxLength(64);
            entity.Property(terminal => terminal.ScalePort).HasMaxLength(6);
            entity.Property(terminal => terminal.PrinterKind).HasMaxLength(8);
            entity.Property(terminal => terminal.PrinterPort).HasMaxLength(6);
            entity.HasOne<BranchDevice>().WithMany()
                .HasForeignKey(terminal => new { terminal.CompanyId, terminal.BranchId,
                    terminal.ScaleDeviceId })
                .HasPrincipalKey(device => new { device.CompanyId, device.BranchId, device.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<BranchDevice>().WithMany()
                .HasForeignKey(terminal => new { terminal.CompanyId, terminal.BranchId,
                    terminal.PrinterDeviceId })
                .HasPrincipalKey(device => new { device.CompanyId, device.BranchId, device.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Branch>().WithMany()
                .HasForeignKey(terminal => new { terminal.CompanyId, terminal.BranchId })
                .HasPrincipalKey(branch => new { branch.CompanyId, branch.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(terminal => new { terminal.CompanyId, terminal.BranchId, terminal.Name })
                .IsUnique();
            entity.HasIndex(terminal => terminal.CredentialHash)
                .IsUnique().HasFilter("\"CredentialHash\" IS NOT NULL");
        });

        modelBuilder.Entity<BranchDevice>(entity =>
        {
            entity.ToTable("branch_devices");
            entity.HasKey(device => device.Id);
            entity.HasAlternateKey(device => new { device.CompanyId, device.BranchId, device.Id });
            entity.Property(device => device.Name).HasMaxLength(120).IsRequired();
            entity.Property(device => device.Type).HasMaxLength(12).IsRequired();
            entity.Property(device => device.Driver).HasMaxLength(16).IsRequired();
            entity.Property(device => device.Port).HasMaxLength(6).IsRequired();
            entity.HasOne<Branch>().WithMany()
                .HasForeignKey(device => new { device.CompanyId, device.BranchId })
                .HasPrincipalKey(branch => new { branch.CompanyId, branch.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(device => new { device.CompanyId, device.BranchId, device.Name }).IsUnique();
        });

        modelBuilder.Entity<CompanyPresentation>(entity =>
        {
            entity.ToTable("company_presentations","platform_access");
            entity.HasKey(p=>p.CompanyId);
            entity.Property(p=>p.DisplayName).HasMaxLength(200).IsRequired();
            entity.Property(p=>p.Address).HasMaxLength(300); entity.Property(p=>p.Phone).HasMaxLength(40);
            entity.Property(p=>p.Email).HasMaxLength(254); entity.Property(p=>p.Website).HasMaxLength(300);
            entity.Property(p=>p.UpdatedAtUtc).IsConcurrencyToken();
            entity.HasOne<Company>().WithOne().HasForeignKey<CompanyPresentation>(p=>p.CompanyId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UserIdentity>().WithMany().HasForeignKey(p=>p.UpdatedByUserId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ArcaRegistrySettings>(entity=>
        {
            entity.ToTable("arca_registry_settings","platform_access");entity.HasKey(s=>s.CompanyId);
            entity.Property(s=>s.RepresentedCuit).HasMaxLength(11).IsRequired();
            entity.Property(s=>s.CertificateSubject).HasMaxLength(500);
            entity.Property(s=>s.CertificateThumbprint).HasMaxLength(40);
            entity.Property(s=>s.UpdatedAtUtc).IsConcurrencyToken();
            entity.HasOne<Company>().WithOne().HasForeignKey<ArcaRegistrySettings>(s=>s.CompanyId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UserIdentity>().WithMany().HasForeignKey(s=>s.UpdatedByUserId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ArcaCompanySettings>(entity =>
        {
            entity.ToTable("arca_company_settings", table =>
            {
                table.HasCheckConstraint("CK_arca_company_settings_point_of_sale",
                    "\"PointOfSale\" > 0 AND \"PointOfSale\" < 99999");
                table.HasCheckConstraint("CK_arca_company_settings_certificate_range",
                    "\"CertificateNotAfterUtc\" IS NULL OR \"CertificateNotAfterUtc\" > \"CertificateNotBeforeUtc\"");
            });
            entity.HasKey(settings => settings.CompanyId);
            entity.Property(settings => settings.IssuerCuit).HasMaxLength(11).IsRequired();
            entity.Property(settings => settings.IssuerName).HasMaxLength(200).IsRequired();
            entity.Property(settings => settings.IssuerAddress).HasMaxLength(300).IsRequired();
            entity.Property(settings => settings.IssuerIibb).HasMaxLength(40);
            entity.Property(settings => settings.CertificateSubject).HasMaxLength(500);
            entity.Property(settings => settings.CertificateThumbprint).HasMaxLength(40);
            entity.HasOne<Company>().WithOne().HasForeignKey<ArcaCompanySettings>(settings => settings.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UserIdentity>().WithMany().HasForeignKey(settings => settings.UpdatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<MercadoPagoGatewaySettings>(entity =>
        {
            entity.ToTable("mercado_pago_gateway_settings", "payments_cash");
            entity.HasKey(settings => settings.CompanyId);
            entity.Property(settings => settings.SellerUserId).HasMaxLength(30).IsRequired();
            entity.Ignore(settings => settings.HasAccessToken);
            entity.Ignore(settings => settings.HasWebhookSecret);
            entity.HasOne<Company>().WithOne()
                .HasForeignKey<MercadoPagoGatewaySettings>(settings => settings.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UserIdentity>().WithMany()
                .HasForeignKey(settings => settings.UpdatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<MercadoPagoRegisterSettings>(entity =>
        {
            entity.ToTable("mercado_pago_register_settings", "payments_cash");
            entity.HasKey(settings => new { settings.CompanyId, settings.PosTerminalId });
            entity.Property(settings => settings.QrExternalPosId).HasMaxLength(40);
            entity.Property(settings => settings.PointTerminalId).HasMaxLength(100);
            entity.HasOne<PosTerminal>().WithOne()
                .HasForeignKey<MercadoPagoRegisterSettings>(settings =>
                    new { settings.CompanyId, settings.BranchId, settings.PosTerminalId })
                .HasPrincipalKey<PosTerminal>(terminal =>
                    new { terminal.CompanyId, terminal.BranchId, terminal.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UserIdentity>().WithMany()
                .HasForeignKey(settings => settings.UpdatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(settings => new { settings.CompanyId, settings.QrExternalPosId })
                .IsUnique().HasFilter("\"QrExternalPosId\" IS NOT NULL");
            entity.HasIndex(settings => new { settings.CompanyId, settings.PointTerminalId })
                .IsUnique().HasFilter("\"PointTerminalId\" IS NOT NULL");
        });

        modelBuilder.Entity<CloverPaymentIntent>(entity =>
        {
            entity.ToTable("clover_payment_intents", "payments_cash");entity.HasKey(x=>x.Id);
            entity.Property(x=>x.PaymentMode).HasMaxLength(8).HasDefaultValue("card");
            entity.Property(x=>x.Amount).HasPrecision(14,2);entity.Ignore(x=>x.AmountCents);
            entity.Property(x=>x.Status).HasConversion<int>();entity.Property(x=>x.UpdatedAtUtc).IsConcurrencyToken();
            entity.Property(x=>x.ClientId).HasMaxLength(13);entity.Property(x=>x.MerchantId).HasMaxLength(13);
            entity.Property(x=>x.DeviceId).HasMaxLength(100);entity.Property(x=>x.RemoteApplicationId).HasMaxLength(27);
            entity.Property(x=>x.ExternalId).HasMaxLength(32);entity.Property(x=>x.ExternalReferenceId).HasMaxLength(12);
            entity.Property(x=>x.ProviderPaymentId).HasMaxLength(100);entity.Property(x=>x.LastReason).HasMaxLength(80);
            entity.HasIndex(x=>x.ExternalId).IsUnique();entity.HasIndex(x=>x.CheckoutInstrumentId).IsUnique();
            entity.HasIndex(x=>new{x.MerchantId,x.ExternalReferenceId}).IsUnique();
            entity.HasIndex(x=>new{x.MerchantId,x.DeviceId}).IsUnique().HasFilter("\"ConfirmedSaleId\" IS NULL AND \"Status\" <> 3");
            entity.HasIndex(x=>new{x.MerchantId,x.ProviderPaymentId}).IsUnique().HasFilter("\"ProviderPaymentId\" IS NOT NULL");
            entity.HasOne<PosTerminal>().WithMany().HasForeignKey(x=>new{x.CompanyId,x.BranchId,x.PosTerminalId})
                .HasPrincipalKey(x=>new{x.CompanyId,x.BranchId,x.Id}).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<SaleDraft>().WithMany().HasForeignKey(x=>x.SaleDraftId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<CashierShift>().WithMany().HasForeignKey(x=>x.CashierShiftId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UserIdentity>().WithMany().HasForeignKey(x=>x.CashierId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<SaleCheckout>().WithMany().HasForeignKey(x=>x.SaleCheckoutId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<SaleCheckoutInstrument>().WithMany().HasForeignKey(x=>x.CheckoutInstrumentId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ConfirmedSale>().WithMany().HasForeignKey(x=>x.ConfirmedSaleId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<CloverRegisterSettings>(entity =>
        {
            entity.ToTable("clover_register_settings", "payments_cash");
            entity.HasKey(x => new { x.CompanyId, x.PosTerminalId });
            entity.Property(x => x.ClientId).HasMaxLength(13).IsRequired();
            entity.Property(x => x.MerchantId).HasMaxLength(13).IsRequired();
            entity.Property(x => x.RemoteApplicationId).HasMaxLength(27).IsRequired();
            entity.Property(x => x.DeviceId).HasMaxLength(100).IsRequired();
            entity.Property(x => x.UpdatedAtUtc).IsConcurrencyToken();
            entity.HasIndex(x => new { x.MerchantId, x.DeviceId }).IsUnique();
            entity.HasOne<PosTerminal>().WithOne()
                .HasForeignKey<CloverRegisterSettings>(x => new { x.CompanyId, x.BranchId, x.PosTerminalId })
                .HasPrincipalKey<PosTerminal>(x => new { x.CompanyId, x.BranchId, x.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<CloverGatewaySettings>().WithMany().HasForeignKey(x => x.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UserIdentity>().WithMany().HasForeignKey(x => x.UpdatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<CloverGatewaySettings>(entity =>
        {
            entity.ToTable("clover_gateway_settings", "payments_cash");
            entity.HasKey(settings => settings.CompanyId);
            entity.Property(settings => settings.ClientId).HasMaxLength(100).IsRequired();
            entity.Property(settings => settings.MerchantId).HasMaxLength(100).IsRequired();
            entity.Property(settings => settings.UpdatedAtUtc).IsConcurrencyToken();
            entity.Ignore(settings => settings.HasClientSecret);
            entity.Ignore(settings => settings.IsConnected);
            entity.HasIndex(settings => settings.MerchantId).IsUnique();
            entity.HasOne<Company>().WithOne()
                .HasForeignKey<CloverGatewaySettings>(settings => settings.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UserIdentity>().WithMany()
                .HasForeignKey(settings => settings.UpdatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<CloverOAuthAttempt>(entity =>
        {
            entity.ToTable("clover_oauth_attempts", "payments_cash");
            entity.HasKey(attempt => attempt.StateHash);
            entity.Property(attempt => attempt.StateHash).HasMaxLength(64).IsRequired();
            entity.HasOne<Company>().WithMany()
                .HasForeignKey(attempt => attempt.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UserIdentity>().WithMany()
                .HasForeignKey(attempt => attempt.UserId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(attempt => new { attempt.CompanyId, attempt.ExpiresAtUtc });
        });

        modelBuilder.Entity<UserAssignment>(entity =>
        {
            entity.ToTable("user_assignments");
            entity.HasKey(assignment => assignment.Id);
            entity.HasOne<UserIdentity>().WithMany().HasForeignKey(assignment => assignment.UserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Role>().WithMany().HasForeignKey(assignment => assignment.RoleId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Company>().WithMany().HasForeignKey(assignment => assignment.CompanyId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Branch>().WithMany()
                .HasForeignKey(assignment => new { assignment.CompanyId, assignment.BranchId })
                .HasPrincipalKey(branch => new { branch.CompanyId, branch.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(assignment => new { assignment.UserId, assignment.RoleId, assignment.CompanyId })
                .IsUnique()
                .HasFilter("\"BranchId\" IS NULL");
            entity.HasIndex(assignment => new { assignment.UserId, assignment.RoleId, assignment.CompanyId, assignment.BranchId })
                .IsUnique()
                .HasFilter("\"BranchId\" IS NOT NULL");
        });

        modelBuilder.Entity<UserSession>(entity =>
        {
            entity.ToTable("sessions", table => table.HasCheckConstraint(
                "CK_sessions_context_pair",
                "\"BranchId\" IS NULL OR \"CompanyId\" IS NOT NULL"));
            entity.HasKey(session => session.Id);
            entity.Property(session => session.TokenHash).HasMaxLength(64).IsRequired();
            entity.HasIndex(session => session.TokenHash).IsUnique();
            entity.HasIndex(session => new { session.UserId, session.ExpiresAtUtc });
            entity.HasOne<UserIdentity>().WithMany().HasForeignKey(session => session.UserId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Company>().WithMany().HasForeignKey(session => session.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Branch>().WithMany()
                .HasForeignKey(session => new { session.CompanyId, session.BranchId })
                .HasPrincipalKey(branch => new { branch.CompanyId, branch.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<PosTerminal>().WithMany()
                .HasForeignKey(session => session.PosTerminalId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<PriceList>(entity =>
        {
            entity.ToTable("price_lists", "catalog_pricing");
            entity.HasKey(list => list.Id);
            entity.HasAlternateKey(list => new { list.CompanyId, list.Id });
            entity.Property(list => list.Name).HasMaxLength(160).IsRequired();
            entity.HasIndex(list => new { list.CompanyId, list.Name }).IsUnique();
            entity.HasOne<Company>().WithMany().HasForeignKey(list => list.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<CustomerAccount>(entity =>
        {
            entity.ToTable("customers", "customers_credit");
            entity.HasKey(customer => customer.Id);
            entity.HasAlternateKey(customer => new { customer.CompanyId, customer.Id });
            entity.Property(customer => customer.Code).HasMaxLength(80).IsRequired();
            entity.Property(customer => customer.NormalizedCode).HasMaxLength(80).IsRequired();
            entity.Property(customer => customer.Name).HasMaxLength(200).IsRequired();
            entity.Property(customer => customer.FiscalTaxStatus).HasConversion<int?>();
            entity.Property(customer => customer.FiscalDocumentNumber).HasMaxLength(11);
            entity.Property(customer => customer.FiscalAddress).HasMaxLength(200);
            entity.Property(customer => customer.FiscalLocality).HasMaxLength(100);
            entity.Property(customer => customer.FiscalProvince).HasMaxLength(100);
            entity.Property(customer=>customer.Email).HasMaxLength(254);
            entity.Property(customer=>customer.Phone).HasMaxLength(40);
            entity.Property(customer=>customer.FiscalPostalCode).HasMaxLength(16);
            entity.Property(customer=>customer.FiscalDocumentType).HasMaxLength(8);
            entity.Property(customer=>customer.ArcaDataJson).HasColumnType("jsonb");
            entity.Property(customer=>customer.ProfileUpdatedAtUtc).IsConcurrencyToken();
            entity.Ignore(customer => customer.CanChargeToAccount);
            entity.HasOne<Company>().WithMany().HasForeignKey(customer => customer.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(customer => new { customer.CompanyId, customer.NormalizedCode }).IsUnique();
            entity.HasIndex(customer => new { customer.CompanyId, customer.Name });
        });

        modelBuilder.Entity<CustomerSaleCharge>(entity =>
        {
            entity.ToTable("sale_charges", "customers_credit", table =>
                table.HasCheckConstraint("CK_sale_charges_amount_positive", "\"Amount\" > 0"));
            entity.HasKey(charge => charge.Id);
            entity.HasAlternateKey(charge => new { charge.CompanyId, charge.CustomerId, charge.SaleId });
            entity.Property(charge => charge.Amount).HasPrecision(12, 2);
            entity.HasOne<CustomerAccount>().WithMany()
                .HasForeignKey(charge => new { charge.CompanyId, charge.CustomerId })
                .HasPrincipalKey(customer => new { customer.CompanyId, customer.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ConfirmedSale>().WithMany()
                .HasForeignKey(charge => new { charge.CompanyId, charge.SaleId })
                .HasPrincipalKey(sale => new { sale.CompanyId, sale.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Branch>().WithMany()
                .HasForeignKey(charge => new { charge.CompanyId, charge.BranchId })
                .HasPrincipalKey(branch => new { branch.CompanyId, branch.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<CashierShift>().WithMany()
                .HasForeignKey(charge => new { charge.CompanyId, charge.CashierShiftId })
                .HasPrincipalKey(shift => new { shift.CompanyId, shift.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UserIdentity>().WithMany().HasForeignKey(charge => charge.CashierId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(charge => charge.SaleId).IsUnique();
            entity.HasIndex(charge => new { charge.CompanyId, charge.CustomerId, charge.CreatedAtUtc });
        });

        modelBuilder.Entity<CustomerCollectionReceipt>(entity =>
        {
            entity.ToTable("collection_receipts", "customers_credit", table =>
            {
                table.HasCheckConstraint("CK_collection_receipts_amounts",
                    "\"Amount\" > 0 AND \"CreditAmount\" >= 0 AND \"CreditAmount\" <= \"Amount\"");
                table.HasCheckConstraint("CK_collection_receipts_origin",
                    "\"Origin\" IN (0, 1) AND ((\"Origin\" = 0 AND \"ReplacesReceiptId\" IS NULL) OR (\"Origin\" = 1 AND \"ReplacesReceiptId\" IS NOT NULL))");
                table.HasCheckConstraint("CK_collection_receipts_void",
                    "\"IsVoided\" = (\"VoidedAtUtc\" IS NOT NULL)");
            });
            entity.HasKey(receipt => receipt.Id);
            entity.HasAlternateKey(receipt => new { receipt.CompanyId, receipt.Id });
            entity.Property(receipt => receipt.ReceiptNumber).ValueGeneratedOnAdd();
            entity.Property(receipt => receipt.RequestHash).HasMaxLength(64).IsRequired();
            entity.Property(receipt => receipt.Method).HasConversion<int>().IsRequired();
            entity.Property(receipt => receipt.Origin).HasConversion<int>().IsRequired();
            entity.Property(receipt => receipt.Amount).HasPrecision(12, 2);
            entity.Property(receipt => receipt.CreditAmount).HasPrecision(12, 2);
            entity.Ignore(receipt => receipt.ChangeAmount);
            entity.HasOne<CustomerAccount>().WithMany()
                .HasForeignKey(receipt => new { receipt.CompanyId, receipt.CustomerId })
                .HasPrincipalKey(customer => new { customer.CompanyId, customer.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Branch>().WithMany()
                .HasForeignKey(receipt => new { receipt.CompanyId, receipt.BranchId })
                .HasPrincipalKey(branch => new { branch.CompanyId, branch.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<CashierShift>().WithMany()
                .HasForeignKey(receipt => new { receipt.CompanyId, receipt.CashierShiftId })
                .HasPrincipalKey(shift => new { shift.CompanyId, shift.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<PosTerminal>().WithMany()
                .HasForeignKey(receipt => new { receipt.CompanyId, receipt.BranchId, receipt.PosTerminalId })
                .HasPrincipalKey(terminal => new { terminal.CompanyId, terminal.BranchId, terminal.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UserIdentity>().WithMany().HasForeignKey(receipt => receipt.CashierId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<CustomerCollectionReceipt>().WithMany()
                .HasForeignKey(receipt => new { receipt.CompanyId, receipt.ReplacesReceiptId })
                .HasPrincipalKey(original => new { original.CompanyId, original.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(receipt => receipt.ReceiptNumber).IsUnique();
            entity.HasIndex(receipt => new { receipt.CompanyId, receipt.OperationId }).IsUnique();
            entity.HasIndex(receipt => new { receipt.CompanyId, receipt.CustomerId, receipt.CreatedAtUtc });
            entity.HasIndex(receipt => new { receipt.CompanyId, receipt.CashierShiftId });
            entity.HasMany(receipt => receipt.Allocations).WithOne(allocation => allocation.Receipt)
                .HasForeignKey(allocation => new { allocation.CompanyId, allocation.ReceiptId })
                .HasPrincipalKey(receipt => new { receipt.CompanyId, receipt.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasMany(receipt => receipt.Payments).WithOne(payment => payment.Receipt)
                .HasForeignKey(payment => payment.ReceiptId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<CustomerCollectionPayment>(entity =>
        {
            entity.ToTable("collection_payments", "customers_credit", table =>
            {
                table.HasCheckConstraint("CK_collection_payments_tendered_positive", "\"TenderedAmount\" > 0");
                table.HasCheckConstraint("CK_collection_payments_applied_valid",
                    "\"AppliedAmount\" > 0 OR (\"Method\" = 0 AND \"AppliedAmount\" = 0)");
                table.HasCheckConstraint("CK_collection_payments_applied_lte_tendered",
                    "\"AppliedAmount\" <= \"TenderedAmount\"");
            });
            entity.HasKey(payment => payment.Id);
            entity.Property(payment => payment.Method).HasConversion<int>().IsRequired();
            entity.Property(payment => payment.TenderedAmount).HasPrecision(12, 2);
            entity.Property(payment => payment.AppliedAmount).HasPrecision(12, 2);
            entity.HasIndex(payment => new { payment.ReceiptId, payment.Method }).IsUnique();
        });

        modelBuilder.Entity<CustomerCollectionCorrection>(entity =>
        {
            entity.ToTable("collection_corrections", "customers_credit", table =>
            {
                table.HasCheckConstraint("CK_collection_corrections_amount", "\"Amount\" > 0");
                table.HasCheckConstraint("CK_collection_corrections_kind",
                    "\"Kind\" IN (0, 1) AND ((\"Kind\" = 0 AND \"ReplacementReceiptId\" IS NOT NULL) OR (\"Kind\" = 1 AND \"ReplacementReceiptId\" IS NULL))");
            });
            entity.HasKey(correction => correction.Id);
            entity.Property(correction => correction.CorrectionNumber).ValueGeneratedOnAdd();
            entity.Property(correction => correction.RequestHash).HasMaxLength(64).IsRequired();
            entity.Property(correction => correction.Reason).HasMaxLength(240).IsRequired();
            entity.Property(correction => correction.Kind).HasConversion<int>().IsRequired();
            entity.Property(correction => correction.Amount).HasPrecision(12, 2);
            entity.HasOne<CustomerCollectionReceipt>().WithMany()
                .HasForeignKey(correction => new { correction.CompanyId, correction.OriginalReceiptId })
                .HasPrincipalKey(receipt => new { receipt.CompanyId, receipt.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<CustomerCollectionReceipt>().WithMany()
                .HasForeignKey(correction => new { correction.CompanyId, correction.ReplacementReceiptId })
                .HasPrincipalKey(receipt => new { receipt.CompanyId, receipt.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<CashierShift>().WithMany()
                .HasForeignKey(correction => new { correction.CompanyId, correction.CashierShiftId })
                .HasPrincipalKey(shift => new { shift.CompanyId, shift.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<PosTerminal>().WithMany()
                .HasForeignKey(correction => new { correction.CompanyId, correction.BranchId, correction.PosTerminalId })
                .HasPrincipalKey(terminal => new { terminal.CompanyId, terminal.BranchId, terminal.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UserIdentity>().WithMany().HasForeignKey(correction => correction.CashierId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(correction => correction.CorrectionNumber).IsUnique();
            entity.HasIndex(correction => new { correction.CompanyId, correction.OperationId }).IsUnique();
            entity.HasIndex(correction => new { correction.CompanyId, correction.OriginalReceiptId }).IsUnique();
            entity.HasIndex(correction => new { correction.CompanyId, correction.CreatedAtUtc });
        });

        modelBuilder.Entity<CustomerCollectionAllocation>(entity =>
        {
            entity.ToTable("collection_allocations", "customers_credit", table =>
                table.HasCheckConstraint("CK_collection_allocations_amount_positive", "\"Amount\" > 0"));
            entity.HasKey(allocation => allocation.Id);
            entity.Property(allocation => allocation.Amount).HasPrecision(12, 2);
            entity.HasOne<CustomerSaleCharge>().WithMany()
                .HasForeignKey(allocation => new { allocation.CompanyId, allocation.CustomerId, allocation.SaleId })
                .HasPrincipalKey(charge => new { charge.CompanyId, charge.CustomerId, charge.SaleId })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(allocation => new { allocation.ReceiptId, allocation.SaleId }).IsUnique();
            entity.HasIndex(allocation => new { allocation.CompanyId, allocation.CustomerId, allocation.SaleId });
        });

        modelBuilder.Entity<CustomerCreditApplication>(entity =>
        {
            entity.ToTable("credit_applications", "customers_credit", table =>
                table.HasCheckConstraint("CK_credit_applications_amount_positive", "\"Amount\" > 0"));
            entity.HasKey(application => application.Id);
            entity.Property(application => application.Amount).HasPrecision(12, 2);
            entity.HasOne<CustomerAccount>().WithMany()
                .HasForeignKey(application => new { application.CompanyId, application.CustomerId })
                .HasPrincipalKey(customer => new { customer.CompanyId, customer.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ConfirmedSale>().WithMany()
                .HasForeignKey(application => new { application.CompanyId, application.SaleId })
                .HasPrincipalKey(sale => new { sale.CompanyId, sale.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<CashierShift>().WithMany()
                .HasForeignKey(application => new { application.CompanyId, application.CashierShiftId })
                .HasPrincipalKey(shift => new { shift.CompanyId, shift.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UserIdentity>().WithMany()
                .HasForeignKey(application => application.CashierId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(application => application.SaleId).IsUnique();
            entity.HasIndex(application => new { application.CompanyId, application.CustomerId, application.CreatedAtUtc });
        });

        modelBuilder.Entity<BranchPriceList>(entity =>
        {
            entity.ToTable("branch_price_lists", "catalog_pricing");
            entity.HasKey(link => new { link.BranchId, link.PriceListId });
            entity.HasOne<Branch>().WithMany()
                .HasForeignKey(link => new { link.CompanyId, link.BranchId })
                .HasPrincipalKey(branch => new { branch.CompanyId, branch.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<PriceList>().WithMany()
                .HasForeignKey(link => new { link.CompanyId, link.PriceListId })
                .HasPrincipalKey(list => new { list.CompanyId, list.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(link => new { link.CompanyId, link.BranchId, link.IsActive });
        });

        modelBuilder.Entity<Supplier>(entity =>
        {
            entity.ToTable("suppliers", "inventory");
            entity.HasKey(supplier => supplier.Id);
            entity.HasAlternateKey(supplier => new { supplier.CompanyId, supplier.Id });
            entity.Property(supplier => supplier.Code).HasMaxLength(80).IsRequired();
            entity.Property(supplier => supplier.NormalizedCode).HasMaxLength(80).IsRequired();
            entity.Property(supplier => supplier.Name).HasMaxLength(200).IsRequired();
            entity.Property(supplier => supplier.Identification).HasMaxLength(40);
            entity.HasOne<Company>().WithMany().HasForeignKey(supplier => supplier.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(supplier => new { supplier.CompanyId, supplier.NormalizedCode })
                .IsUnique();
        });

        modelBuilder.Entity<ProductCategory>(entity =>
        {
            entity.ToTable("categories", "catalog_pricing", table =>
                table.HasCheckConstraint("CK_categories_count_policy", "\"CountPolicy\" IN (0, 1)"));
            entity.HasKey(category => category.Id);
            entity.HasAlternateKey(category => new { category.CompanyId, category.Id });
            entity.Property(category => category.Name).HasMaxLength(120).IsRequired();
            entity.Property(category => category.CountPolicy).HasConversion<int>()
                .HasDefaultValue(StockCountPolicy.TheoreticalStock).IsRequired();
            entity.HasOne<Company>().WithMany().HasForeignKey(category => category.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(category => new { category.CompanyId, category.Name }).IsUnique();
        });

        modelBuilder.Entity<BarcodeProfile>(entity =>
        {
            entity.ToTable("barcode_profiles", "inventory");
            entity.HasKey(profile => profile.Id);
            entity.Property(profile => profile.Name).HasMaxLength(120).IsRequired();
            entity.Property(profile => profile.NormalizedName).HasMaxLength(120).IsRequired();
            entity.Property(profile => profile.Formula).HasMaxLength(512).IsRequired();
            entity.Property(profile => profile.WeightField).HasMaxLength(80).IsRequired();
            entity.HasOne<Company>().WithMany().HasForeignKey(profile => profile.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(profile => new { profile.CompanyId, profile.NormalizedName, profile.Revision })
                .IsUnique();
        });

        modelBuilder.Entity<InventoryPiece>(entity =>
        {
            entity.ToTable("pieces", "inventory", table =>
            {
                table.HasCheckConstraint("CK_pieces_received_weight_positive", "\"ReceivedWeightKg\" > 0");
                table.HasCheckConstraint("CK_pieces_status", "\"Status\" BETWEEN 0 AND 6");
                table.HasCheckConstraint("CK_pieces_reservation_owner", "(\"Status\" = 1 AND (\"ReservedBySaleDraftId\" IS NOT NULL) <> (\"ReservedByProductionOrderId\" IS NOT NULL) AND \"ReservedAtUtc\" IS NOT NULL) OR (\"Status\" <> 1 AND \"ReservedBySaleDraftId\" IS NULL AND \"ReservedByProductionOrderId\" IS NULL AND \"ReservedAtUtc\" IS NULL)");
            });
            entity.HasKey(piece => piece.Id);
            entity.Property(piece => piece.SourceSystem).HasMaxLength(120).IsRequired();
            entity.Property(piece => piece.NormalizedSourceSystem).HasMaxLength(120).IsRequired();
            entity.Property(piece => piece.ExternalIdentifier).HasMaxLength(80).IsRequired();
            entity.Property(piece => piece.RawBarcode).HasMaxLength(80).IsRequired();
            entity.Property(piece => piece.IdentifierField).HasMaxLength(80).IsRequired();
            entity.Property(piece => piece.ReceivedWeightKg).HasPrecision(12, 3);
            entity.Property(piece => piece.Status).HasConversion<int>().IsRequired();
            entity.Property(piece => piece.StateChangedAtUtc).IsRequired();
            entity.HasOne<SaleDraft>().WithMany()
                .HasForeignKey(piece => new { piece.CompanyId, piece.ReservedBySaleDraftId })
                .HasPrincipalKey(draft => new { draft.CompanyId, draft.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ProductionOrder>().WithMany()
                .HasForeignKey(piece => new { piece.CompanyId, piece.ReservedByProductionOrderId })
                .HasPrincipalKey(order => new { order.CompanyId, order.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ProductionOrder>().WithMany()
                .HasForeignKey(piece => new { piece.CompanyId, piece.ProductionOrderId })
                .HasPrincipalKey(order => new { order.CompanyId, order.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Branch>().WithMany()
                .HasForeignKey(piece => new { piece.CompanyId, piece.BranchId })
                .HasPrincipalKey(branch => new { branch.CompanyId, branch.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<CatalogProduct>().WithMany()
                .HasForeignKey(piece => new { piece.CompanyId, piece.ProductId })
                .HasPrincipalKey(product => new { product.CompanyId, product.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<BarcodeProfile>().WithMany().HasForeignKey(piece => piece.BarcodeProfileId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<InventoryMovement>().WithMany().HasForeignKey(piece => piece.InventoryMovementId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UserIdentity>().WithMany().HasForeignKey(piece => piece.ReceivedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(piece => new
            {
                piece.CompanyId,
                piece.NormalizedSourceSystem,
                piece.ExternalIdentifier
            }).IsUnique().HasFilter("\"Status\" <> 3");
            entity.HasIndex(piece => new { piece.CompanyId, piece.BranchId, piece.OperationId }).IsUnique();
            entity.HasIndex(piece => new { piece.CompanyId, piece.OriginPieceId }).IsUnique()
                .HasFilter("\"OriginPieceId\" IS NOT NULL");
            entity.HasIndex(piece => new { piece.CompanyId, piece.BranchId, piece.Status });
            entity.HasIndex(piece => new { piece.CompanyId, piece.ReservedBySaleDraftId });
            entity.HasIndex(piece => new { piece.CompanyId, piece.ReservedByProductionOrderId });
            entity.HasIndex(piece => new { piece.CompanyId, piece.ProductionOrderId });
            entity.HasIndex(piece => new
            {
                piece.CompanyId,
                piece.BranchId,
                piece.ProductId,
                piece.ReceivedAtUtc
            });
        });

        modelBuilder.Entity<InventoryPieceStateEvent>(entity =>
        {
            entity.ToTable("piece_state_events", "inventory", table =>
            {
                table.HasCheckConstraint("CK_piece_state_events_status", "\"Status\" BETWEEN 0 AND 6 AND (\"PreviousStatus\" IS NULL OR \"PreviousStatus\" BETWEEN 0 AND 6)");
                table.HasCheckConstraint("CK_piece_state_events_kind", "\"Kind\" BETWEEN 0 AND 13");
                table.HasCheckConstraint("CK_piece_state_events_reconciliation_evidence", "(\"Kind\" = 8 AND \"PreviousStatus\" IS NOT NULL AND \"PreviousStatus\" = 5 AND \"Status\" IN (0, 6) AND \"ActorUserId\" IS NOT NULL AND \"ReconciliationOperationId\" IS NOT NULL AND \"EvidenceReference\" IS NOT NULL AND \"ObservedWeightKg\" IS NOT NULL AND \"CountedOnHand\" IS NOT NULL AND \"CountedAtUtc\" IS NOT NULL) OR (\"Kind\" <> 8 AND \"ReconciliationOperationId\" IS NULL AND \"EvidenceReference\" IS NULL AND \"EvidenceSha256\" IS NULL AND \"ObservedWeightKg\" IS NULL AND \"CountedOnHand\" IS NULL AND \"CountedAtUtc\" IS NULL AND \"InventoryMovementId\" IS NULL)");
            });
            entity.HasKey(item => item.Id);
            entity.Property(item => item.PreviousStatus).HasConversion<int?>();
            entity.Property(item => item.Status).HasConversion<int>().IsRequired();
            entity.Property(item => item.Kind).HasConversion<int>().IsRequired();
            entity.Property(item => item.Reason).HasMaxLength(240).IsRequired();
            entity.Property(item => item.EvidenceReference).HasMaxLength(512);
            entity.Property(item => item.EvidenceSha256).HasMaxLength(64);
            entity.Property(item => item.ObservedWeightKg).HasPrecision(12, 3);
            entity.Property(item => item.CountedOnHand).HasPrecision(12, 3);
            entity.HasIndex(item => new { item.CompanyId, item.ReconciliationOperationId })
                .IsUnique().HasFilter("\"ReconciliationOperationId\" IS NOT NULL");
            entity.HasOne<InventoryPiece>().WithMany()
                .HasForeignKey(item => item.PieceId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<SaleDraft>().WithMany()
                .HasForeignKey(item => new { item.CompanyId, item.SaleDraftId })
                .HasPrincipalKey(draft => new { draft.CompanyId, draft.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ProductionOrder>().WithMany()
                .HasForeignKey(item => new { item.CompanyId, item.ProductionOrderId })
                .HasPrincipalKey(order => new { order.CompanyId, order.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UserIdentity>().WithMany()
                .HasForeignKey(item => item.ActorUserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<InventoryMovement>().WithMany()
                .HasForeignKey(item => item.InventoryMovementId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(item => new { item.CompanyId, item.BranchId, item.PieceId, item.CreatedAtUtc });
        });

        modelBuilder.Entity<CatalogProduct>(entity =>
        {
            entity.ToTable("products", "catalog_pricing", table =>
            {
                table.HasCheckConstraint("CK_products_cost_positive", "\"Cost\" > 0");
                table.HasCheckConstraint("CK_products_sale_mode", "\"SaleMode\" IN (0, 1)");
                table.HasCheckConstraint("CK_products_count_policy_override",
                    "\"CountPolicyOverride\" IS NULL OR \"CountPolicyOverride\" IN (0, 1)");
                table.HasCheckConstraint("CK_products_anatomical_group",
                    "(\"AnatomicalGroup\" IS NULL) = (\"AnatomicalGroupNormalized\" IS NULL)");
            });
            entity.HasKey(product => product.Id);
            entity.HasAlternateKey(product => new { product.CompanyId, product.Id });
            entity.Property(product => product.Code).HasMaxLength(80).IsRequired();
            entity.Property(product => product.NormalizedCode).HasMaxLength(80).IsRequired();
            entity.Property(product => product.Name).HasMaxLength(200).IsRequired();
            entity.Property(product => product.Unit).HasMaxLength(24).IsRequired();
            entity.Property(product => product.Cost).HasPrecision(12, 2);
            entity.Property(product => product.AllowSaleWithoutStock).HasDefaultValue(true);
            entity.Property(product => product.CountPolicyOverride).HasConversion<int?>();
            entity.Property(product => product.AnatomicalGroup).HasMaxLength(120);
            entity.Property(product => product.AnatomicalGroupNormalized).HasMaxLength(120);
            entity.Property(product => product.ScalePlu).HasMaxLength(8);
            entity.HasOne<Company>().WithMany().HasForeignKey(product => product.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ProductCategory>().WithMany()
                .HasForeignKey(product => new { product.CompanyId, product.CategoryId })
                .HasPrincipalKey(category => new { category.CompanyId, category.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(product => new { product.CompanyId, product.NormalizedCode }).IsUnique();
            entity.HasIndex(product => new { product.CompanyId, product.ScalePlu }).IsUnique();
            entity.HasIndex(product => new { product.CompanyId, product.CategoryId, product.IsActive });
            entity.HasIndex(product => new { product.CompanyId, product.AnatomicalGroupNormalized });
        });

        modelBuilder.Entity<TaxCatalogEntry>(entity =>
        {
            entity.ToTable("tax_catalog_entries", "catalog_pricing", table =>
            {
                table.HasCheckConstraint("CK_tax_catalog_entries_kind", "\"Kind\" IN (0, 1)");
                table.HasCheckConstraint("CK_tax_catalog_entries_rate",
                    "\"RatePercent\" >= 0 AND \"RatePercent\" <= 100");
            });
            entity.HasKey(tax => tax.Id);
            entity.HasAlternateKey(tax => new { tax.CompanyId, tax.Id });
            entity.Property(tax => tax.Code).HasMaxLength(40).IsRequired();
            entity.Property(tax => tax.Name).HasMaxLength(120).IsRequired();
            entity.Property(tax => tax.Kind).HasConversion<int>();
            entity.Property(tax => tax.RatePercent).HasPrecision(5, 2);
            entity.HasOne<Company>().WithMany().HasForeignKey(tax => tax.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UserIdentity>().WithMany().HasForeignKey(tax => tax.CreatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UserIdentity>().WithMany().HasForeignKey(tax => tax.DeactivatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(tax => new { tax.CompanyId, tax.Code }).IsUnique();
        });

        modelBuilder.Entity<ProductTaxRule>(entity =>
        {
            entity.ToTable("product_tax_rules", "catalog_pricing", table =>
            {
                table.HasCheckConstraint("CK_product_tax_rules_treatment",
                    "\"Treatment\" IN (0, 1, 2) AND (\"Treatment\" = 0 OR \"RatePercent\" = 0)");
                table.HasCheckConstraint("CK_product_tax_rules_catalog_treatment",
                    "\"TaxCatalogEntryId\" IS NULL OR \"Treatment\" = 0");
                table.HasCheckConstraint("CK_product_tax_rules_rate",
                    "\"RatePercent\" >= 0 AND \"RatePercent\" <= 100");
                table.HasCheckConstraint("CK_product_tax_rules_dates",
                    "\"EffectiveToUtc\" IS NULL OR \"EffectiveToUtc\" > \"EffectiveFromUtc\"");
            });
            entity.HasKey(rule => rule.Id);
            entity.Property(rule => rule.RatePercent).HasPrecision(5, 2);
            entity.HasOne<CatalogProduct>().WithMany()
                .HasForeignKey(rule => new { rule.CompanyId, rule.ProductId })
                .HasPrincipalKey(product => new { product.CompanyId, product.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<TaxCatalogEntry>().WithMany()
                .HasForeignKey(rule => new { rule.CompanyId, rule.TaxCatalogEntryId })
                .HasPrincipalKey(tax => new { tax.CompanyId, tax.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UserIdentity>().WithMany().HasForeignKey(rule => rule.ChangedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(rule => new { rule.CompanyId, rule.ProductId, rule.EffectiveToUtc })
                .HasFilter("\"EffectiveToUtc\" IS NULL").IsUnique();
            entity.HasIndex(rule => new { rule.CompanyId, rule.ProductId, rule.EffectiveFromUtc })
                .IsUnique();
        });

        modelBuilder.Entity<OtherTaxAssignment>(entity =>
        {
            entity.ToTable("other_tax_assignments", "catalog_pricing", table =>
                table.HasCheckConstraint("CK_other_tax_assignments_dates",
                    "\"EffectiveToUtc\" IS NULL OR \"EffectiveToUtc\" > \"EffectiveFromUtc\""));
            entity.HasKey(assignment => assignment.Id);
            entity.HasOne<CatalogProduct>().WithMany()
                .HasForeignKey(assignment => new { assignment.CompanyId, assignment.ProductId })
                .HasPrincipalKey(product => new { product.CompanyId, product.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<TaxCatalogEntry>().WithMany()
                .HasForeignKey(assignment => new { assignment.CompanyId, assignment.TaxCatalogEntryId })
                .HasPrincipalKey(tax => new { tax.CompanyId, tax.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UserIdentity>().WithMany()
                .HasForeignKey(assignment => assignment.AssignedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UserIdentity>().WithMany()
                .HasForeignKey(assignment => assignment.RemovedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(assignment => new
                { assignment.CompanyId, assignment.ProductId, assignment.TaxCatalogEntryId,
                    assignment.EffectiveToUtc })
                .HasFilter("\"EffectiveToUtc\" IS NULL").IsUnique();
            entity.HasIndex(assignment => new
                { assignment.CompanyId, assignment.TaxCatalogEntryId, assignment.EffectiveToUtc });
        });

        modelBuilder.Entity<AdminImportOperation>(entity =>
        {
            entity.ToTable("admin_import_operations", "catalog_pricing");
            entity.HasKey(operation => new { operation.CompanyId, operation.OperationId });
            entity.Property(operation => operation.Kind).HasMaxLength(32).IsRequired();
            entity.Property(operation => operation.RequestHash).HasMaxLength(64).IsRequired();
            entity.Property(operation => operation.ResultJson).HasColumnType("jsonb").IsRequired();
            entity.HasOne<Company>().WithMany().HasForeignKey(operation => operation.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UserIdentity>().WithMany().HasForeignKey(operation => operation.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ProductCostVersion>(entity =>
        {
            entity.ToTable("product_cost_versions", "catalog_pricing", table =>
            {
                table.HasCheckConstraint("CK_product_cost_versions_amount_positive", "\"Amount\" > 0");
                table.HasCheckConstraint("CK_product_cost_versions_effective_range",
                    "\"EffectiveToUtc\" IS NULL OR \"EffectiveToUtc\" > \"EffectiveFromUtc\"");
            });
            entity.HasKey(cost => cost.Id);
            entity.Property(cost => cost.Amount).HasPrecision(12, 2);
            entity.HasOne<CatalogProduct>().WithMany()
                .HasForeignKey(cost => new { cost.CompanyId, cost.ProductId })
                .HasPrincipalKey(product => new { product.CompanyId, product.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UserIdentity>().WithMany().HasForeignKey(cost => cost.ChangedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(cost => new { cost.CompanyId, cost.ProductId, cost.EffectiveToUtc })
                .HasFilter("\"EffectiveToUtc\" IS NULL").IsUnique();
            entity.HasIndex(cost => new { cost.CompanyId, cost.ProductId, cost.EffectiveFromUtc })
                .IsUnique();
        });

        modelBuilder.Entity<ProductCode>(entity =>
        {
            entity.ToTable("product_codes", "catalog_pricing", table =>
                table.HasCheckConstraint("CK_product_codes_kind_factor",
                    "(\"Kind\" = 'SaleAlternative' AND \"UnitsPerPackage\" IS NULL) OR " +
                    "(\"Kind\" = 'PurchasePackage' AND \"UnitsPerPackage\" BETWEEN 2 AND 100000)"));
            entity.HasKey(code => new { code.ProductId, code.NormalizedCode });
            entity.Property(code => code.Code).HasMaxLength(80).IsRequired();
            entity.Property(code => code.NormalizedCode).HasMaxLength(80).IsRequired();
            entity.Property(code => code.Kind).HasConversion<string>()
                .HasMaxLength(32).HasDefaultValue(ProductCodeKind.SaleAlternative);
            entity.HasOne<CatalogProduct>().WithMany()
                .HasForeignKey(code => new { code.CompanyId, code.ProductId })
                .HasPrincipalKey(product => new { product.CompanyId, product.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(code => new { code.CompanyId, code.NormalizedCode }).IsUnique();
        });

        modelBuilder.Entity<ProductPrice>(entity =>
        {
            entity.ToTable("product_prices", "catalog_pricing", table =>
            {
                table.HasCheckConstraint("CK_product_prices_amount_positive", "\"Amount\" > 0");
                table.HasCheckConstraint(
                    "CK_product_prices_effective_range",
                    "\"EffectiveToUtc\" IS NULL OR \"EffectiveToUtc\" > \"EffectiveFromUtc\"");
            });
            entity.HasKey(price => price.Id);
            entity.Property(price => price.Amount).HasPrecision(12, 2);
            entity.HasOne<PriceList>().WithMany()
                .HasForeignKey(price => new { price.CompanyId, price.PriceListId })
                .HasPrincipalKey(list => new { list.CompanyId, list.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<CatalogProduct>().WithMany()
                .HasForeignKey(price => new { price.CompanyId, price.ProductId })
                .HasPrincipalKey(product => new { product.CompanyId, product.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UserIdentity>().WithMany().HasForeignKey(price => price.ChangedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(price => new
            {
                price.CompanyId,
                price.PriceListId,
                price.ProductId,
                price.EffectiveFromUtc
            }).IsUnique();
            entity.HasIndex(price => new { price.CompanyId, price.PriceListId, price.ProductId })
                .IsUnique()
                .HasFilter("\"EffectiveToUtc\" IS NULL");
        });

        modelBuilder.Entity<ScaleManualOverride>(entity =>
        {
            entity.ToTable("scale_manual_overrides", "pos_sales", table =>
            {
                table.HasCheckConstraint("CK_scale_manual_override_weight",
                    "\"AppliedWeightKg\" IS NULL OR \"AppliedWeightKg\" > 0");
                table.HasCheckConstraint("CK_scale_manual_override_application",
                    "(\"AppliedSaleDraftId\" IS NULL AND \"AppliedWeightKg\" IS NULL AND \"AppliedAtUtc\" IS NULL) OR (\"AppliedSaleDraftId\" IS NOT NULL AND \"AppliedWeightKg\" IS NOT NULL AND \"AppliedAtUtc\" IS NOT NULL)");
            });
            entity.HasKey(item => item.Id);
            entity.Property(item => item.Id).ValueGeneratedNever();
            entity.Property(item => item.Reason).HasMaxLength(200).IsRequired();
            entity.Property(item => item.AppliedWeightKg).HasPrecision(12, 3);
            entity.HasOne<Branch>().WithMany().HasForeignKey(item =>
                    new { item.CompanyId, item.BranchId })
                .HasPrincipalKey(branch => new { branch.CompanyId, branch.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<PosTerminal>().WithMany().HasForeignKey(item =>
                    new { item.CompanyId, item.BranchId, item.PosTerminalId })
                .HasPrincipalKey(terminal => new { terminal.CompanyId, terminal.BranchId, terminal.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<CashierShift>().WithMany().HasForeignKey(item => item.CashierShiftId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UserIdentity>().WithMany().HasForeignKey(item => item.CashierId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UserIdentity>().WithMany().HasForeignKey(item => item.AuthorizedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<CatalogProduct>().WithMany().HasForeignKey(item =>
                    new { item.CompanyId, item.ProductId })
                .HasPrincipalKey(product => new { product.CompanyId, product.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<SaleDraft>().WithMany().HasForeignKey(item => item.AppliedSaleDraftId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(item => new { item.CompanyId, item.BranchId, item.AuthorizedAtUtc });
        });

        modelBuilder.Entity<SaleDraft>(entity =>
        {
            entity.ToTable("sale_drafts", "pos_sales", table => table.HasCheckConstraint(
                "CK_sale_drafts_discount", "\"DiscountAmount\" >= 0 AND (\"DiscountAmount\" = 0 OR \"DiscountReason\" IS NOT NULL)"));
            entity.HasKey(draft => draft.Id);
            entity.HasAlternateKey(draft => new { draft.CompanyId, draft.Id });
            entity.Property(draft => draft.CreatedAtUtc).IsRequired();
            entity.Property(draft => draft.UpdatedAtUtc).IsRequired();
            entity.Property(draft => draft.Status).HasConversion<int>().IsRequired();
            entity.Property(draft => draft.TicketSlot).HasConversion<string>().HasMaxLength(1).IsRequired();
            entity.Property(draft => draft.DiscountAmount).HasPrecision(12, 2);
            entity.Property(draft => draft.DiscountReason).HasMaxLength(200);
            entity.HasOne<Branch>().WithMany()
                .HasForeignKey(draft => new { draft.CompanyId, draft.BranchId })
                .HasPrincipalKey(branch => new { branch.CompanyId, branch.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<PriceList>().WithMany()
                .HasForeignKey(draft => new { draft.CompanyId, draft.PriceListId })
                .HasPrincipalKey(list => new { list.CompanyId, list.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UserIdentity>().WithMany().HasForeignKey(draft => draft.UserId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<PosTerminal>().WithMany()
                .HasForeignKey(draft => new { draft.CompanyId, draft.BranchId, draft.PosTerminalId })
                .HasPrincipalKey(terminal => new { terminal.CompanyId, terminal.BranchId, terminal.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<CashierShift>().WithMany()
                .HasForeignKey(draft => new { draft.CompanyId, draft.CashierShiftId })
                .HasPrincipalKey(shift => new { shift.CompanyId, shift.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UserIdentity>().WithMany().HasForeignKey(draft => draft.CancelledByUserId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasMany(draft => draft.Lines).WithOne()
                .HasForeignKey(line => line.SaleDraftId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(draft => new { draft.CompanyId, draft.BranchId, draft.UserId, draft.TicketSlot })
                .IsUnique().HasFilter("\"Status\" = 0");
        });

        modelBuilder.Entity<SaleDraftLine>(entity =>
        {
            entity.ToTable("sale_draft_lines", "pos_sales", table =>
            {
                table.HasCheckConstraint("CK_sale_draft_lines_quantity_positive", "\"Quantity\" > 0");
                table.HasCheckConstraint("CK_sale_draft_lines_price_positive", "\"UnitPrice\" > 0");
                table.HasCheckConstraint("CK_sale_draft_lines_piece_count", "\"PieceCount\" IS NULL OR \"PieceCount\" BETWEEN 1 AND 10000");
            });
            entity.HasKey(line => line.Id);
            entity.Property(line => line.Id).ValueGeneratedNever();
            entity.Property(line => line.ProductCode).HasMaxLength(80).IsRequired();
            entity.Property(line => line.ProductName).HasMaxLength(200).IsRequired();
            entity.Property(line => line.Unit).HasMaxLength(24).IsRequired();
            entity.Property(line => line.SaleMode).HasConversion<int>().IsRequired();
            entity.Property(line => line.Quantity).HasPrecision(12, 3);
            entity.Property(line => line.UnitPrice).HasPrecision(12, 2);
            entity.Property(line => line.PieceIdentifier).HasMaxLength(80);
            entity.Property(line => line.ScaleLabelReference).HasMaxLength(80);
            entity.Property(line => line.WeightSource).HasConversion<int>();
            entity.HasOne<ScaleManualOverride>().WithMany()
                .HasForeignKey(line => line.ScaleManualOverrideId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(line => line.ScaleManualOverrideId).IsUnique()
                .HasFilter("\"ScaleManualOverrideId\" IS NOT NULL");
            entity.Property(line => line.PieceCount);
            entity.HasOne<InventoryPiece>().WithMany().HasForeignKey(line => line.InventoryPieceId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<CatalogProduct>().WithMany()
                .HasForeignKey(line => new { line.CompanyId, line.ProductId })
                .HasPrincipalKey(product => new { product.CompanyId, product.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(line => line.SaleDraftId);
        });

        modelBuilder.Entity<ConfirmedSale>(entity =>
        {
            entity.ToTable("confirmed_sales", "pos_sales", table =>
            {
                table.HasCheckConstraint("CK_confirmed_sales_total_positive", "\"Total\" > 0");
                table.HasCheckConstraint("CK_confirmed_sales_discount", "\"DiscountAmount\" >= 0 AND (\"DiscountAmount\" = 0 OR \"DiscountReason\" IS NOT NULL)");
                table.HasCheckConstraint("CK_confirmed_sales_account_charge",
                    "\"AccountChargeAmount\" >= 0 AND \"CreditAppliedAmount\" >= 0 AND \"AccountChargeAmount\" + \"CreditAppliedAmount\" <= \"Total\" AND (\"AccountChargeAmount\" + \"CreditAppliedAmount\" = 0 OR (\"CustomerId\" IS NOT NULL AND \"CustomerCode\" IS NOT NULL AND \"CustomerName\" IS NOT NULL))");
                table.HasCheckConstraint("CK_confirmed_sales_document_type", "\"DocumentType\" IN (0, 1, 2) AND \"RecipientTaxStatus\" IN (0, 1, 2, 3)");
            });
            entity.HasKey(sale => sale.Id);
            entity.HasAlternateKey(sale => new { sale.CompanyId, sale.Id });
            entity.Property(sale => sale.Total).HasPrecision(12, 2);
            entity.Property(sale => sale.AccountChargeAmount).HasPrecision(12, 2);
            entity.Property(sale => sale.CreditAppliedAmount).HasPrecision(12, 2);
            entity.Property(sale => sale.DiscountAmount).HasPrecision(12, 2);
            entity.Property(sale => sale.DiscountReason).HasMaxLength(200);
            entity.Property(sale => sale.CustomerCode).HasMaxLength(80);
            entity.Property(sale => sale.CustomerName).HasMaxLength(200);
            entity.Property(sale => sale.FiscalCustomerCode).HasMaxLength(80);
            entity.Property(sale => sale.PurchaseOrderNumber).HasMaxLength(80);
            entity.Property(sale => sale.RecipientName).HasMaxLength(200);
            entity.Property(sale => sale.RecipientDocumentNumber).HasMaxLength(11);
            entity.Property(sale => sale.RecipientAddress).HasMaxLength(200);
            entity.Property(sale => sale.RecipientLocality).HasMaxLength(100);
            entity.Property(sale => sale.RecipientProvince).HasMaxLength(100);
            entity.Property(sale=>sale.RecipientEmail).HasMaxLength(254);
            entity.Property(sale=>sale.RecipientPhone).HasMaxLength(40);
            entity.Property(sale=>sale.RecipientDocumentType).HasMaxLength(8);
            entity.Property(sale => sale.PaymentRequestHash).HasMaxLength(64).IsRequired();
            entity.HasOne<CustomerAccount>().WithMany()
                .HasForeignKey(sale => new { sale.CompanyId, sale.CustomerId })
                .HasPrincipalKey(customer => new { customer.CompanyId, customer.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<CustomerAccount>().WithMany()
                .HasForeignKey(sale => new { sale.CompanyId, sale.FiscalCustomerId })
                .HasPrincipalKey(customer => new { customer.CompanyId, customer.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Branch>().WithMany()
                .HasForeignKey(sale => new { sale.CompanyId, sale.BranchId })
                .HasPrincipalKey(branch => new { branch.CompanyId, branch.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UserIdentity>().WithMany().HasForeignKey(sale => sale.CashierId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<PosTerminal>().WithMany()
                .HasForeignKey(sale => new { sale.CompanyId, sale.BranchId, sale.PosTerminalId })
                .HasPrincipalKey(terminal => new { terminal.CompanyId, terminal.BranchId, terminal.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<CashierShift>().WithMany()
                .HasForeignKey(sale => new { sale.CompanyId, sale.CashierShiftId })
                .HasPrincipalKey(shift => new { shift.CompanyId, shift.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<PriceList>().WithMany()
                .HasForeignKey(sale => new { sale.CompanyId, sale.PriceListId })
                .HasPrincipalKey(list => new { list.CompanyId, list.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<SaleDraft>().WithMany()
                .HasForeignKey(sale => new { sale.CompanyId, sale.SourceDraftId })
                .HasPrincipalKey(draft => new { draft.CompanyId, draft.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(sale => new { sale.CompanyId, sale.SourceDraftId }).IsUnique();
            entity.HasIndex(sale => new { sale.CompanyId, sale.ConfirmedAtUtc });
            entity.HasIndex(sale => new { sale.CompanyId, sale.BranchId, sale.PosTerminalId, sale.ConfirmedAtUtc });
            entity.HasMany(sale => sale.Lines).WithOne().HasForeignKey(line => line.SaleId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasMany(sale => sale.Payments).WithOne().HasForeignKey(payment => payment.SaleId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<CustomerSaleReturnCredit>(entity=>
        {
            entity.ToTable("sale_return_credits","customers_credit",t=>t.HasCheckConstraint("CK_sale_return_credits_amount","\"DebtReduction\" >= 0 AND \"CreditIncrease\" >= 0 AND \"DebtReduction\" + \"CreditIncrease\" > 0"));
            entity.HasKey(c=>c.SaleReturnId);entity.Property(c=>c.DebtReduction).HasPrecision(12,2);entity.Property(c=>c.CreditIncrease).HasPrecision(12,2);
            entity.HasOne<SaleReturn>().WithOne().HasForeignKey<CustomerSaleReturnCredit>(c=>new{c.CompanyId,c.SaleId,c.SaleReturnId}).HasPrincipalKey<SaleReturn>(r=>new{r.CompanyId,r.SaleId,r.Id}).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<CustomerAccount>().WithMany().HasForeignKey(c=>new{c.CompanyId,c.CustomerId}).HasPrincipalKey(c=>new{c.CompanyId,c.Id}).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<SaleReturn>(entity =>
        {
            entity.ToTable("sale_returns","pos_sales",table=>table.HasCheckConstraint("CK_sale_returns_total","\"Total\" > 0 AND \"AccountAmount\" >= 0 AND \"AccountAmount\" <= \"Total\""));
            entity.HasKey(r=>r.Id);entity.HasAlternateKey(r=>new{r.CompanyId,r.SaleId,r.Id});
            entity.Property(r=>r.Number).UseIdentityByDefaultColumn();entity.HasIndex(r=>r.Number).IsUnique();
            entity.Property(r=>r.Total).HasPrecision(12,2);entity.Property(r=>r.AccountAmount).HasPrecision(12,2);
            entity.Property(r=>r.Reason).HasMaxLength(240);entity.Property(r=>r.RequestHash).HasMaxLength(64);
            entity.Ignore(r=>r.FiscalReady);
            entity.HasOne<ConfirmedSale>().WithMany().HasForeignKey(r=>new{r.CompanyId,r.SaleId}).HasPrincipalKey(s=>new{s.CompanyId,s.Id}).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<CashierShift>().WithMany().HasForeignKey(r=>new{r.CompanyId,r.CashierShiftId}).HasPrincipalKey(s=>new{s.CompanyId,s.Id}).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<PosTerminal>().WithMany().HasForeignKey(r=>new{r.CompanyId,r.BranchId,r.PosTerminalId}).HasPrincipalKey(t=>new{t.CompanyId,t.BranchId,t.Id}).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UserIdentity>().WithMany().HasForeignKey(r=>r.CashierId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(r=>new{r.CompanyId,r.OperationId}).IsUnique();
            entity.HasIndex(r=>new{r.CompanyId,r.BranchId,r.CreatedAtUtc});
            entity.HasMany(r=>r.Lines).WithOne().HasForeignKey(l=>l.SaleReturnId).OnDelete(DeleteBehavior.Restrict);
            entity.HasMany(r=>r.Refunds).WithOne().HasForeignKey(l=>l.SaleReturnId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<SaleReturnLine>(entity=>
        {
            entity.ToTable("sale_return_lines","pos_sales",t=>t.HasCheckConstraint("CK_sale_return_lines_amount","\"Quantity\" > 0 AND \"Total\" > 0 AND \"TaxAmount\" >= 0 AND \"TaxableBase\" >= 0"));entity.HasKey(l=>l.Id);
            entity.Property(l=>l.Quantity).HasPrecision(12,3);entity.Property(l=>l.Total).HasPrecision(12,2);
            entity.Property(l=>l.TaxableBase).HasPrecision(12,2);entity.Property(l=>l.TaxAmount).HasPrecision(12,2);
            entity.Property(l=>l.TaxRatePercent).HasPrecision(5,2);entity.Property(l=>l.TaxTreatment).HasConversion<int?>();
            entity.HasOne<ConfirmedSaleLine>().WithMany().HasForeignKey(l=>l.SaleLineId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(l=>new{l.SaleReturnId,l.SaleLineId}).IsUnique();
        });
        modelBuilder.Entity<SaleReturnRefund>(entity=>
        {
            entity.ToTable("sale_return_refunds","pos_sales",t=>t.HasCheckConstraint("CK_sale_return_refunds_amount","\"Amount\" > 0 AND \"Status\" IN (0,1,2,3,4)"));entity.HasKey(r=>r.Id);
            entity.Property(r=>r.Amount).HasPrecision(12,2);entity.Property(r=>r.Method).HasConversion<int>();entity.Property(r=>r.Status).HasConversion<int>();
            entity.Property(r=>r.Reference).HasMaxLength(200);entity.Property(r=>r.ProviderRefundId).HasMaxLength(100);
            entity.HasOne<SalePayment>().WithMany().HasForeignKey(r=>r.SalePaymentId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(r=>new{r.SaleReturnId,r.SalePaymentId}).IsUnique();
        });

        modelBuilder.Entity<FiscalDocument>(entity =>
        {
            entity.ToTable("fiscal_documents", "pos_sales", table =>
            {
                table.HasCheckConstraint("CK_fiscal_documents_status", "\"Status\" IN (0, 1, 2, 3)");
                table.HasCheckConstraint("CK_fiscal_documents_authorization",
                    "(\"Status\" = 3 AND \"Cae\" IS NOT NULL AND \"CaeExpiry\" IS NOT NULL AND \"AuthorizedAtUtc\" IS NOT NULL) OR (\"Status\" <> 3 AND \"Cae\" IS NULL AND \"CaeExpiry\" IS NULL AND \"AuthorizedAtUtc\" IS NULL)");
            });
            entity.HasKey(document => document.Id);
            entity.Property(document => document.IssuerCuit).HasMaxLength(11).IsRequired();
            entity.Property(document => document.IssuerName).HasMaxLength(200);
            entity.Property(document => document.IssuerAddress).HasMaxLength(300);
            entity.Property(document => document.IssuerIibb).HasMaxLength(40);
            entity.Property(document => document.Total).HasPrecision(12, 2);
            entity.Property(document => document.Cae).HasMaxLength(14);
            entity.Property(document => document.ErrorCodes).HasMaxLength(140);
            entity.Property(document => document.Status).HasConversion<int>();
            entity.HasOne<ConfirmedSale>().WithMany()
                .HasForeignKey(document => new { document.CompanyId, document.SaleId })
                .HasPrincipalKey(sale => new { sale.CompanyId, sale.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(document => new
            {
                document.IssuerCuit,
                document.PointOfSale,
                document.VoucherType,
                document.Number
            }).IsUnique().HasFilter("\"Status\" <> 2");
            entity.HasIndex(document => new { document.CompanyId, document.SaleId })
                .IsUnique().HasFilter("\"Status\" <> 2 AND \"SaleReturnId\" IS NULL");
            entity.HasOne<SaleReturn>().WithMany().HasForeignKey(d=>new{d.CompanyId,d.SaleId,d.SaleReturnId}).HasPrincipalKey(r=>new{r.CompanyId,r.SaleId,r.Id}).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(d=>new{d.CompanyId,d.SaleReturnId}).IsUnique().HasFilter("\"Status\" <> 2 AND \"SaleReturnId\" IS NOT NULL");
        });

        modelBuilder.Entity<FiscalDocumentSnapshot>(entity =>
        {
            entity.ToTable("fiscal_document_snapshots", "pos_sales", table =>
            {
                table.HasCheckConstraint("CK_fiscal_document_snapshots_amounts",
                    "\"Total\" > 0 AND \"TaxableBase\" >= 0 AND \"VatAmount\" >= 0 AND \"ExemptAmount\" >= 0 AND \"NotTaxedAmount\" >= 0 AND \"ReceiverVatConditionCode\" > 0 AND \"Total\" = \"TaxableBase\" + \"VatAmount\" + \"ExemptAmount\" + \"NotTaxedAmount\"");
            });
            entity.HasKey(snapshot => snapshot.FiscalDocumentId);
            entity.Property(snapshot => snapshot.Total).HasPrecision(12, 2);
            entity.Property(snapshot => snapshot.TaxableBase).HasPrecision(12, 2);
            entity.Property(snapshot => snapshot.VatAmount).HasPrecision(12, 2);
            entity.Property(snapshot => snapshot.ExemptAmount).HasPrecision(12, 2);
            entity.Property(snapshot => snapshot.NotTaxedAmount).HasPrecision(12, 2);
            entity.HasOne<FiscalDocument>().WithOne(document => document.Snapshot)
                .HasForeignKey<FiscalDocumentSnapshot>(snapshot => snapshot.FiscalDocumentId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasMany(snapshot => snapshot.VatLines).WithOne()
                .HasForeignKey(line => line.FiscalDocumentId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.Navigation(snapshot => snapshot.VatLines)
                .UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<FiscalDocumentVatLine>(entity =>
        {
            entity.ToTable("fiscal_document_vat_lines", "pos_sales", table =>
            {
                table.HasCheckConstraint("CK_fiscal_document_vat_lines_amounts",
                    "\"ArcaRateCode\" > 0 AND \"RatePercent\" >= 0 AND \"TaxableBase\" > 0 AND \"TaxAmount\" >= 0");
            });
            entity.HasKey(line => new { line.FiscalDocumentId, line.ArcaRateCode });
            entity.Property(line => line.RatePercent).HasPrecision(5, 2);
            entity.Property(line => line.TaxableBase).HasPrecision(12, 2);
            entity.Property(line => line.TaxAmount).HasPrecision(12, 2);
        });

        modelBuilder.Entity<ConfirmedSaleLine>(entity =>
        {
            entity.ToTable("confirmed_sale_lines", "pos_sales", table =>
            {
                table.HasCheckConstraint("CK_confirmed_sale_lines_quantity_positive", "\"Quantity\" > 0");
                table.HasCheckConstraint("CK_confirmed_sale_lines_unit_price_positive", "\"UnitPrice\" > 0");
                table.HasCheckConstraint("CK_confirmed_sale_lines_piece_count", "\"PieceCount\" IS NULL OR \"PieceCount\" BETWEEN 1 AND 10000");
            });
            entity.HasKey(line => line.Id);
            entity.Property(line => line.ProductCode).HasMaxLength(80).IsRequired();
            entity.Property(line => line.ProductName).HasMaxLength(200).IsRequired();
            entity.Property(line => line.Unit).HasMaxLength(24).IsRequired();
            entity.Property(line => line.SaleMode).HasConversion<int>().IsRequired();
            entity.Property(line => line.Quantity).HasPrecision(12, 3);
            entity.Property(line => line.UnitPrice).HasPrecision(12, 2);
            entity.Property(line => line.LineTotal).HasPrecision(12, 2);
            entity.Property(line => line.OrderDiscountAmount).HasPrecision(12, 2);
            entity.Property(line => line.NetAfterDiscount).HasPrecision(12, 2);
            entity.Property(line => line.TaxTreatment).HasConversion<int?>();
            entity.Property(line => line.TaxRatePercent).HasPrecision(5, 2);
            entity.Property(line => line.TaxableBase).HasPrecision(12, 2);
            entity.Property(line => line.TaxAmount).HasPrecision(12, 2);
            entity.Property(line => line.PieceIdentifier).HasMaxLength(80);
            entity.Property(line => line.ScaleLabelReference).HasMaxLength(80);
            entity.Property(line => line.WeightSource).HasConversion<int>();
            entity.HasOne<ScaleManualOverride>().WithMany()
                .HasForeignKey(line => line.ScaleManualOverrideId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(line => line.ScaleManualOverrideId).IsUnique()
                .HasFilter("\"ScaleManualOverrideId\" IS NOT NULL");
            entity.Property(line => line.PieceCount);
            entity.HasOne<InventoryPiece>().WithMany().HasForeignKey(line => line.InventoryPieceId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(line => new {line.InventoryPieceId,line.SaleId}).IsUnique()
                .HasFilter("\"InventoryPieceId\" IS NOT NULL");
            entity.HasOne<CatalogProduct>().WithMany()
                .HasForeignKey(line => new { line.CompanyId, line.ProductId })
                .HasPrincipalKey(product => new { product.CompanyId, product.Id })
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<SaleCheckout>(entity =>
        {
            entity.ToTable("sale_payment_processes", "payments_cash", table =>
            {
                table.HasCheckConstraint("CK_sale_payment_processes_total", "\"Total\" > 0");
                table.HasCheckConstraint("CK_sale_payment_processes_status", "\"Status\" BETWEEN 0 AND 5");
                table.HasCheckConstraint("CK_sale_payment_processes_revision", "\"Revision\" >= 0");
            });
            entity.HasKey(item => item.Id);
            entity.HasAlternateKey(item => new { item.CompanyId, item.Id });
            entity.Property(item => item.Total).HasPrecision(12, 2);
            entity.Property(item => item.Status).HasConversion<int>().IsRequired();
            entity.Property(item => item.TermsJson).HasColumnType("jsonb").IsRequired();
            entity.Property(item => item.PlanHash).HasMaxLength(64).IsRequired();
            entity.Ignore(item => item.Terms);
            entity.Ignore(item => item.ApprovedAmount);
            entity.Ignore(item => item.RemainingAmount);
            entity.HasOne<SaleDraft>().WithMany()
                .HasForeignKey(item => new { item.CompanyId, item.SaleDraftId })
                .HasPrincipalKey(draft => new { draft.CompanyId, draft.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<CashierShift>().WithMany()
                .HasForeignKey(item => new { item.CompanyId, item.CashierShiftId })
                .HasPrincipalKey(shift => new { shift.CompanyId, shift.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<PosTerminal>().WithMany()
                .HasForeignKey(item => new { item.CompanyId, item.BranchId, item.PosTerminalId })
                .HasPrincipalKey(terminal => new { terminal.CompanyId, terminal.BranchId, terminal.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UserIdentity>().WithMany()
                .HasForeignKey(item => item.CashierId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ConfirmedSale>().WithMany()
                .HasForeignKey(item => item.ConfirmedSaleId).OnDelete(DeleteBehavior.Restrict);
            entity.HasMany(item => item.Instruments).WithOne()
                .HasForeignKey(item => item.SaleCheckoutId).OnDelete(DeleteBehavior.Restrict);
            entity.HasMany(item => item.Events).WithOne()
                .HasForeignKey(item => item.SaleCheckoutId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(item => new { item.CompanyId, item.SaleDraftId }).IsUnique();
            entity.HasIndex(item => new { item.CompanyId, item.CashierShiftId, item.Status });
            entity.HasIndex(item => item.CommitKey).IsUnique()
                .HasFilter("\"CommitKey\" IS NOT NULL");
        });

        modelBuilder.Entity<SaleCheckoutInstrument>(entity =>
        {
            entity.ToTable("sale_payment_instruments", "payments_cash", table =>
            {
                table.HasCheckConstraint("CK_sale_payment_instruments_amount", "\"Amount\" > 0");
                table.HasCheckConstraint("CK_sale_payment_instruments_status", "\"Status\" BETWEEN 0 AND 4");
            });
            entity.HasKey(item => item.Id);
            entity.Property(item => item.Id).ValueGeneratedNever();
            entity.Property(item => item.Method).HasConversion<int>().IsRequired();
            entity.Property(item => item.Status).HasConversion<int>().IsRequired();
            entity.Property(item => item.Amount).HasPrecision(12, 2);
            entity.Property(item => item.Reference).HasMaxLength(200);
            entity.Property(item => item.DetailsJson).HasMaxLength(2000);
            entity.Ignore(item => item.Details);
            entity.HasOne<PointPaymentIntent>().WithMany()
                .HasForeignKey(item => item.PointPaymentIntentId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(item => item.PointPaymentIntentId).IsUnique()
                .HasFilter("\"PointPaymentIntentId\" IS NOT NULL");
            entity.HasIndex(item => new { item.SaleCheckoutId, item.Status });
        });

        modelBuilder.Entity<SaleCheckoutEvent>(entity =>
        {
            entity.ToTable("sale_payment_events", "payments_cash");
            entity.HasKey(item => item.Id);
            entity.Property(item => item.Id).ValueGeneratedNever();
            entity.Property(item => item.FromStatus).HasMaxLength(32).IsRequired();
            entity.Property(item => item.ToStatus).HasMaxLength(32).IsRequired();
            entity.Property(item => item.Reference).HasMaxLength(200);
            entity.HasOne<UserIdentity>().WithMany()
                .HasForeignKey(item => item.ActorUserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(item => new { item.SaleCheckoutId, item.CreatedAtUtc });
        });

        modelBuilder.Entity<SalePayment>(entity =>
        {
            entity.ToTable("sale_payments", "payments_cash", table =>
            {
                table.HasCheckConstraint("CK_sale_payments_tendered_positive", "\"TenderedAmount\" > 0");
                table.HasCheckConstraint("CK_sale_payments_applied_positive", "\"AppliedAmount\" > 0");
            });
            entity.HasKey(payment => payment.Id);
            entity.Property(payment => payment.Method).HasConversion<int>().IsRequired();
            entity.Property(payment => payment.TenderedAmount).HasPrecision(12, 2);
            entity.Property(payment => payment.AppliedAmount).HasPrecision(12, 2);
            entity.HasOne<SaleCheckoutInstrument>().WithMany()
                .HasForeignKey(payment => payment.CheckoutInstrumentId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(payment => payment.CheckoutInstrumentId).IsUnique()
                .HasFilter("\"CheckoutInstrumentId\" IS NOT NULL");
        });

        modelBuilder.Entity<PointPaymentIntent>(entity =>
        {
            entity.ToTable("point_payment_intents", "payments_cash", table =>
            {
                table.HasCheckConstraint("CK_point_payment_intents_amount_positive", "\"Amount\" > 0");
                table.HasCheckConstraint("CK_point_payment_intents_status", "\"Status\" BETWEEN 0 AND 7");
                table.HasCheckConstraint("CK_point_payment_intents_mode", "\"Mode\" BETWEEN 0 AND 2");
                table.HasCheckConstraint("CK_point_payment_intents_owner",
                    "(\"SaleDraftId\" IS NOT NULL AND \"CustomerCollectionOperationId\" IS NULL AND \"CustomerId\" IS NULL) OR " +
                    "(\"SaleDraftId\" IS NULL AND \"CustomerCollectionOperationId\" IS NOT NULL AND \"CustomerId\" IS NOT NULL)");
            });
            entity.HasKey(intent => intent.Id);
            entity.Property(intent => intent.Amount).HasPrecision(12, 2);
            entity.Property(intent => intent.Status).HasConversion<int>().IsRequired();
            entity.Property(intent => intent.Mode).HasConversion<int>().IsRequired();
            entity.Property(intent => intent.TerminalId).HasMaxLength(100).IsRequired();
            entity.Property(intent => intent.QrData).HasMaxLength(4096);
            entity.Property(intent => intent.ProviderOrderId).HasMaxLength(100);
            entity.Property(intent => intent.ProviderPaymentId).HasMaxLength(100);
            entity.Property(intent => intent.ProviderOrderStatus).HasMaxLength(40);
            entity.Property(intent => intent.ProviderPaymentStatus).HasMaxLength(40);
            entity.Property(intent => intent.ProviderPaymentStatusDetail).HasMaxLength(80);
            entity.Ignore(intent => intent.ExternalReference);
            entity.HasOne<SaleDraft>().WithMany()
                .HasForeignKey(intent => new { intent.CompanyId, intent.SaleDraftId })
                .HasPrincipalKey(draft => new { draft.CompanyId, draft.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<CashierShift>().WithMany()
                .HasForeignKey(intent => new { intent.CompanyId, intent.CashierShiftId })
                .HasPrincipalKey(shift => new { shift.CompanyId, shift.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<PosTerminal>().WithMany()
                .HasForeignKey(intent => new { intent.CompanyId, intent.BranchId, intent.PosTerminalId })
                .HasPrincipalKey(terminal => new { terminal.CompanyId, terminal.BranchId, terminal.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UserIdentity>().WithMany()
                .HasForeignKey(intent => intent.CashierId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ConfirmedSale>().WithMany()
                .HasForeignKey(intent => intent.ConfirmedSaleId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<SaleCheckoutInstrument>().WithMany()
                .HasForeignKey(intent => intent.CheckoutInstrumentId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<CustomerCollectionReceipt>().WithMany()
                .HasForeignKey(intent => intent.ConfirmedCollectionReceiptId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(intent => intent.ConfirmedSaleId)
                .HasFilter("\"ConfirmedSaleId\" IS NOT NULL");
            entity.HasIndex(intent => intent.CheckoutInstrumentId).IsUnique()
                .HasFilter("\"CheckoutInstrumentId\" IS NOT NULL");
            entity.HasIndex(intent => intent.ConfirmedCollectionReceiptId).IsUnique()
                .HasFilter("\"ConfirmedCollectionReceiptId\" IS NOT NULL");
            entity.HasIndex(intent => intent.IdempotencyKey).IsUnique();
            entity.HasIndex(intent => intent.ProviderOrderId).IsUnique()
                .HasFilter("\"ProviderOrderId\" IS NOT NULL");
            entity.HasIndex(intent => new { intent.CompanyId, intent.SaleDraftId, intent.CreatedAtUtc });
            entity.HasIndex(intent => new { intent.CompanyId, intent.SaleDraftId })
                .IsUnique().HasFilter("\"SaleDraftId\" IS NOT NULL AND \"CheckoutInstrumentId\" IS NULL AND \"Status\" IN (0, 1, 2, 6)");
            entity.HasIndex(intent => new { intent.CompanyId, intent.CustomerCollectionOperationId })
                .IsUnique().HasFilter("\"CustomerCollectionOperationId\" IS NOT NULL AND \"Status\" IN (0, 1, 2, 6)");
        });

        modelBuilder.Entity<CashLedgerMovement>(entity =>
        {
            entity.ToTable("cash_ledger", "payments_cash", table =>
            {
                table.HasCheckConstraint("CK_cash_ledger_amount_nonzero", "\"AmountDelta\" <> 0");
                table.HasCheckConstraint("CK_cash_ledger_kind", "\"Kind\" IN (0, 1, 2, 3, 4, 5, 6, 7)");
            });
            entity.HasKey(movement => movement.Id);
            entity.Property(movement => movement.Method).HasConversion<int>().IsRequired();
            entity.Property(movement => movement.Kind).HasConversion<int>().IsRequired();
            entity.Property(movement => movement.AmountDelta).HasPrecision(12, 2);
            entity.HasOne<CashierShift>().WithMany()
                .HasForeignKey(movement => new { movement.CompanyId, movement.CashierShiftId })
                .HasPrincipalKey(shift => new { shift.CompanyId, shift.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<PosTerminal>().WithMany()
                .HasForeignKey(movement => new { movement.CompanyId, movement.BranchId, movement.PosTerminalId })
                .HasPrincipalKey(terminal => new { terminal.CompanyId, terminal.BranchId, terminal.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Branch>().WithMany()
                .HasForeignKey(movement => new { movement.CompanyId, movement.BranchId })
                .HasPrincipalKey(branch => new { branch.CompanyId, branch.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UserIdentity>().WithMany().HasForeignKey(movement => movement.CashierId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ConfirmedSale>().WithMany()
                .HasForeignKey(movement => new { movement.CompanyId, movement.SaleId })
                .HasPrincipalKey(sale => new { sale.CompanyId, sale.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(movement => new { movement.CompanyId, movement.BranchId, movement.OperationId }).IsUnique();
            entity.HasIndex(movement => new { movement.CashierShiftId, movement.Method, movement.CreatedAtUtc });
            entity.HasIndex(movement => new { movement.CompanyId, movement.CreatedAtUtc });
            entity.HasIndex(movement => new { movement.CompanyId, movement.BranchId, movement.PosTerminalId, movement.CreatedAtUtc });
        });

        modelBuilder.Entity<CashWithdrawalRequest>(entity =>
        {
            entity.ToTable("cash_withdrawal_requests", "pos_sales", table =>
            {
                table.HasCheckConstraint("CK_cash_withdrawal_status", "\"Status\" IN (0, 1, 2)");
                table.HasCheckConstraint("CK_cash_withdrawal_cash", "\"Method\" = 0 AND \"Amount\" > 0");
                table.HasCheckConstraint("CK_cash_withdrawal_decision",
                    "(\"Status\" = 0 AND \"DecidedByUserId\" IS NULL AND \"DecidedAtUtc\" IS NULL AND \"DecisionReason\" IS NULL AND \"LedgerMovementId\" IS NULL) OR (\"Status\" = 1 AND \"DecidedByUserId\" IS NOT NULL AND \"DecidedAtUtc\" IS NOT NULL AND \"DecisionReason\" IS NULL AND \"LedgerMovementId\" IS NOT NULL) OR (\"Status\" = 2 AND \"DecidedByUserId\" IS NOT NULL AND \"DecidedAtUtc\" IS NOT NULL AND \"DecisionReason\" IS NOT NULL AND \"LedgerMovementId\" IS NULL)");
            });
            entity.HasKey(request => request.Id);
            entity.Property(request => request.Method).HasConversion<int>();
            entity.Property(request => request.Status).HasConversion<int>();
            entity.Property(request => request.Amount).HasPrecision(12, 2);
            entity.Property(request => request.Reason).HasMaxLength(500).IsRequired();
            entity.Property(request => request.DecisionReason).HasMaxLength(500);
            entity.HasOne<CashierShift>().WithMany()
                .HasForeignKey(request => new { request.CompanyId, request.CashierShiftId })
                .HasPrincipalKey(shift => new { shift.CompanyId, shift.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Branch>().WithMany()
                .HasForeignKey(request => new { request.CompanyId, request.BranchId })
                .HasPrincipalKey(branch => new { branch.CompanyId, branch.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<PosTerminal>().WithMany()
                .HasForeignKey(request => new { request.CompanyId, request.BranchId, request.PosTerminalId })
                .HasPrincipalKey(terminal => new { terminal.CompanyId, terminal.BranchId, terminal.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UserIdentity>().WithMany()
                .HasForeignKey(request => request.RequestedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UserIdentity>().WithMany()
                .HasForeignKey(request => request.DecidedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<CashLedgerMovement>().WithMany()
                .HasForeignKey(request => request.LedgerMovementId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(request => new { request.CompanyId, request.BranchId, request.OperationId })
                .IsUnique();
            entity.HasIndex(request => new { request.CompanyId, request.CashierShiftId, request.Status });
            entity.HasIndex(request => new { request.CompanyId, request.BranchId, request.Status,
                request.RequestedAtUtc });
            entity.HasIndex(request => request.LedgerMovementId).IsUnique()
                .HasFilter("\"LedgerMovementId\" IS NOT NULL");
        });

        modelBuilder.Entity<BranchInventoryBalance>(entity =>
        {
            entity.ToTable("branch_inventory", "inventory", table =>
            {
                table.HasCheckConstraint("CK_branch_inventory_reserved_range", "\"Reserved\" >= 0 AND \"Quarantined\" >= 0 AND \"ProtectedOnHand\" >= 0 AND \"ProtectedReserved\" >= 0 AND \"Reserved\" >= \"ProtectedReserved\" AND \"ProtectedOnHand\" >= \"ProtectedReserved\" + \"Quarantined\"");
                table.HasCheckConstraint("CK_branch_inventory_reconciliation_lock", "(\"ReconciliationLockId\" IS NULL AND \"ReconciliationLockPieceId\" IS NULL AND \"ReconciliationLockOwnerUserId\" IS NULL AND \"ReconciliationLockStartedAtUtc\" IS NULL AND \"ReconciliationLockExpiresAtUtc\" IS NULL) OR (\"ReconciliationLockId\" IS NOT NULL AND \"ReconciliationLockPieceId\" IS NOT NULL AND \"ReconciliationLockOwnerUserId\" IS NOT NULL AND \"ReconciliationLockStartedAtUtc\" IS NOT NULL AND \"ReconciliationLockExpiresAtUtc\" IS NOT NULL AND \"ReconciliationLockExpiresAtUtc\" > \"ReconciliationLockStartedAtUtc\")");
            });
            entity.HasKey(balance => new { balance.CompanyId, balance.BranchId, balance.ProductId });
            entity.Property(balance => balance.OnHand).HasPrecision(12, 3);
            entity.Property(balance => balance.Reserved).HasPrecision(12, 3);
            entity.Property(balance => balance.Quarantined).HasPrecision(12, 3).HasDefaultValue(0m);
            entity.Property(balance => balance.ProtectedOnHand).HasPrecision(12, 3).HasDefaultValue(0m);
            entity.Property(balance => balance.ProtectedReserved).HasPrecision(12, 3).HasDefaultValue(0m);
            entity.HasOne<Branch>().WithMany()
                .HasForeignKey(balance => new { balance.CompanyId, balance.BranchId })
                .HasPrincipalKey(branch => new { branch.CompanyId, branch.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<CatalogProduct>().WithMany()
                .HasForeignKey(balance => new { balance.CompanyId, balance.ProductId })
                .HasPrincipalKey(product => new { product.CompanyId, product.Id })
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<InventoryMovement>(entity =>
        {
            entity.ToTable("inventory_movements", "inventory", table =>
            {
                table.HasCheckConstraint("CK_inventory_movements_delta_nonzero", "\"QuantityDelta\" <> 0");
                table.HasCheckConstraint("CK_inventory_movements_kind", "\"Kind\" IN (0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10)");
            });
            entity.HasKey(movement => movement.Id);
            entity.Property(movement => movement.QuantityDelta).HasPrecision(12, 3);
            entity.Property(movement => movement.Reason).HasMaxLength(240).IsRequired();
            entity.HasOne<Branch>().WithMany()
                .HasForeignKey(movement => new { movement.CompanyId, movement.BranchId })
                .HasPrincipalKey(branch => new { branch.CompanyId, branch.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<CatalogProduct>().WithMany()
                .HasForeignKey(movement => new { movement.CompanyId, movement.ProductId })
                .HasPrincipalKey(product => new { product.CompanyId, product.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UserIdentity>().WithMany().HasForeignKey(movement => movement.UserId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(movement => new { movement.CompanyId, movement.BranchId, movement.OperationId }).IsUnique();
            entity.HasIndex(movement => new { movement.CompanyId, movement.BranchId, movement.ProductId, movement.CreatedAtUtc });
            entity.HasIndex(movement => new { movement.CompanyId, movement.CreatedAtUtc });
            entity.HasIndex(movement => new { movement.CompanyId, movement.BranchId, movement.CreatedAtUtc });
        });

        modelBuilder.Entity<InventoryReceipt>(entity =>
        {
            entity.ToTable("receipt_documents", "inventory", table =>
            {
                table.HasCheckConstraint("CK_receipt_documents_status", "\"Status\" IN (0, 1, 2)");
                table.HasCheckConstraint("CK_receipt_documents_origin",
                    "(\"SupplierId\" IS NOT NULL AND \"SourceSystem\" IS NULL AND \"SupplierCode\" <> '' AND \"SupplierName\" <> '') OR " +
                    "(\"SupplierId\" IS NULL AND \"SourceSystem\" IS NOT NULL AND \"SupplierCode\" = '' AND \"SupplierName\" = '')");
                table.HasCheckConstraint("CK_receipt_documents_decision",
                    "(\"Status\" = 0 AND \"ApprovedByUserId\" IS NULL AND \"ApprovedAtUtc\" IS NULL AND \"CanceledByUserId\" IS NULL AND \"CanceledAtUtc\" IS NULL) OR " +
                    "(\"Status\" = 1 AND \"ApprovedByUserId\" IS NOT NULL AND \"ApprovedAtUtc\" IS NOT NULL AND \"CanceledByUserId\" IS NULL AND \"CanceledAtUtc\" IS NULL) OR " +
                    "(\"Status\" = 2 AND \"ApprovedByUserId\" IS NULL AND \"ApprovedAtUtc\" IS NULL AND \"CanceledByUserId\" IS NOT NULL AND \"CanceledAtUtc\" IS NOT NULL)");
            });
            entity.HasKey(receipt => receipt.Id);
            entity.HasAlternateKey(receipt => new { receipt.CompanyId, receipt.Id });
            entity.Property(receipt => receipt.SupplierCode).HasMaxLength(80).IsRequired();
            entity.Property(receipt => receipt.SupplierName).HasMaxLength(200).IsRequired();
            entity.Property(receipt => receipt.SupplierIdentification).HasMaxLength(40);
            entity.Property(receipt => receipt.SourceSystem).HasMaxLength(120);
            entity.Property(receipt => receipt.DocumentType).HasMaxLength(40).IsRequired();
            entity.Property(receipt => receipt.DocumentNumber).HasMaxLength(80).IsRequired();
            entity.Property(receipt => receipt.Destination).HasMaxLength(120);
            entity.Property(receipt => receipt.ExternalReference).HasMaxLength(120);
            entity.Property(receipt => receipt.Status).HasConversion<int>().IsRequired();
            entity.Property(receipt => receipt.Version).IsConcurrencyToken();
            entity.HasOne<Branch>().WithMany()
                .HasForeignKey(receipt => new { receipt.CompanyId, receipt.BranchId })
                .HasPrincipalKey(branch => new { branch.CompanyId, branch.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Supplier>().WithMany()
                .HasForeignKey(receipt => new { receipt.CompanyId, receipt.SupplierId })
                .HasPrincipalKey(supplier => new { supplier.CompanyId, supplier.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UserIdentity>().WithMany()
                .HasForeignKey(receipt => receipt.CreatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UserIdentity>().WithMany()
                .HasForeignKey(receipt => receipt.ApprovedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UserIdentity>().WithMany()
                .HasForeignKey(receipt => receipt.CanceledByUserId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(receipt => new { receipt.CompanyId, receipt.BranchId,
                receipt.OperationId }).IsUnique();
            entity.HasIndex(receipt => new { receipt.CompanyId, receipt.BranchId,
                receipt.Status, receipt.CreatedAtUtc });
            entity.HasMany(receipt => receipt.Lines).WithOne()
                .HasForeignKey(line => new { line.CompanyId, line.ReceiptId })
                .HasPrincipalKey(receipt => new { receipt.CompanyId, receipt.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.Navigation(receipt => receipt.Lines)
                .UsePropertyAccessMode(PropertyAccessMode.Field);
            entity.HasMany(receipt => receipt.PieceReads).WithOne()
                .HasForeignKey(read => new { read.CompanyId, read.ReceiptId })
                .HasPrincipalKey(receipt => new { receipt.CompanyId, receipt.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.Navigation(receipt => receipt.PieceReads)
                .UsePropertyAccessMode(PropertyAccessMode.Field);
            entity.HasMany(receipt => receipt.PackageReads).WithOne()
                .HasForeignKey(read => new { read.CompanyId, read.ReceiptId })
                .HasPrincipalKey(receipt => new { receipt.CompanyId, receipt.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.Navigation(receipt => receipt.PackageReads)
                .UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<InventoryReceiptPackageRead>(entity =>
        {
            entity.ToTable("receipt_package_reads", "inventory", table =>
                table.HasCheckConstraint("CK_receipt_package_reads_quantity",
                    "\"UnitsPerPackage\" BETWEEN 2 AND 100000 AND " +
                    "\"PackageCount\" BETWEEN 1 AND 100000 AND " +
                    "\"UnitQuantity\" BETWEEN 1 AND 100000 AND " +
                    "\"UnitQuantity\" = \"PackageCount\"::bigint * \"UnitsPerPackage\""));
            entity.HasKey(read => read.Id);
            entity.Property(read => read.Code).HasMaxLength(80).IsRequired();
            entity.HasOne<InventoryReceiptLine>().WithOne()
                .HasForeignKey<InventoryReceiptPackageRead>(read => new { read.CompanyId, read.LineId })
                .HasPrincipalKey<InventoryReceiptLine>(line => new { line.CompanyId, line.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<CatalogProduct>().WithMany()
                .HasForeignKey(read => new { read.CompanyId, read.ProductId })
                .HasPrincipalKey(product => new { product.CompanyId, product.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UserIdentity>().WithMany()
                .HasForeignKey(read => read.ReadByUserId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(read => new { read.ReceiptId, read.OperationId }).IsUnique();
            entity.HasIndex(read => new { read.CompanyId, read.LineId }).IsUnique();
        });

        modelBuilder.Entity<InventoryReceiptPieceRead>(entity =>
        {
            entity.ToTable("receipt_piece_reads", "inventory", table =>
                table.HasCheckConstraint("CK_receipt_piece_reads_weight_positive", "\"WeightKg\" > 0"));
            entity.HasKey(read => read.Id);
            entity.Property(read => read.SourceSystem).HasMaxLength(120).IsRequired();
            entity.Property(read => read.NormalizedSourceSystem).HasMaxLength(120).IsRequired();
            entity.Property(read => read.IdentifierField).HasMaxLength(80).IsRequired();
            entity.Property(read => read.ExternalIdentifier).HasMaxLength(80).IsRequired();
            entity.Property(read => read.RawBarcode).HasMaxLength(80).IsRequired();
            entity.Property(read => read.WeightKg).HasPrecision(12, 3);
            entity.HasOne<InventoryReceiptLine>().WithOne()
                .HasForeignKey<InventoryReceiptPieceRead>(read => new { read.CompanyId, read.LineId })
                .HasPrincipalKey<InventoryReceiptLine>(line => new { line.CompanyId, line.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<BarcodeProfile>().WithMany()
                .HasForeignKey(read => new { read.CompanyId, read.BarcodeProfileId })
                .HasPrincipalKey(profile => new { profile.CompanyId, profile.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<InventoryPiece>().WithMany()
                .HasForeignKey(read => read.InventoryPieceId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(read => new { read.ReceiptId, read.NormalizedSourceSystem,
                read.ExternalIdentifier }).IsUnique();
            entity.HasIndex(read => new { read.ReceiptId, read.OperationId }).IsUnique();
            entity.HasIndex(read => read.InventoryPieceId).IsUnique()
                .HasFilter("\"InventoryPieceId\" IS NOT NULL");
        });

        modelBuilder.Entity<InventoryReceiptLine>(entity =>
        {
            entity.ToTable("receipt_lines", "inventory", table =>
            {
                table.HasCheckConstraint("CK_receipt_lines_quantity",
                    "\"ReceivedQuantity\" >= 0 AND (\"ExpectedQuantity\" IS NULL OR \"ExpectedQuantity\" >= 0)");
                table.HasCheckConstraint("CK_receipt_lines_difference_status",
                    "\"DifferenceStatus\" IN (0, 1, 2)");
            });
            entity.HasKey(line => line.Id);
            entity.HasAlternateKey(line => new { line.CompanyId, line.Id });
            entity.Property(line => line.ProductCode).HasMaxLength(80).IsRequired();
            entity.Property(line => line.ProductName).HasMaxLength(200).IsRequired();
            entity.Property(line => line.Unit).HasMaxLength(24).IsRequired();
            entity.Property(line => line.SaleMode).HasConversion<int>().IsRequired();
            entity.Property(line => line.ReceivedQuantity).HasPrecision(12, 3);
            entity.Property(line => line.ExpectedQuantity).HasPrecision(12, 3);
            entity.Property(line => line.DifferenceStatus).HasConversion<int>().IsRequired();
            entity.Property(line => line.DifferenceReason).HasMaxLength(240);
            entity.HasOne<CatalogProduct>().WithMany()
                .HasForeignKey(line => new { line.CompanyId, line.ProductId })
                .HasPrincipalKey(product => new { product.CompanyId, product.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UserIdentity>().WithMany()
                .HasForeignKey(line => line.DifferenceResolvedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<InventoryMovement>().WithMany()
                .HasForeignKey(line => line.InventoryMovementId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(line => new { line.CompanyId, line.ReceiptId, line.ProductId });
            entity.HasIndex(line => line.InventoryMovementId).IsUnique()
                .HasFilter("\"InventoryMovementId\" IS NOT NULL");
        });

        modelBuilder.Entity<InventoryTransfer>(entity =>
        {
            entity.ToTable("transfer_documents", "inventory", table =>
            {
                table.HasCheckConstraint("CK_transfer_documents_status", "\"Status\" IN (0, 1, 2)");
                table.HasCheckConstraint("CK_transfer_documents_decision",
                    "(\"Status\" = 0 AND \"DispatchedByUserId\" IS NULL AND \"DispatchedAtUtc\" IS NULL AND \"CanceledByUserId\" IS NULL AND \"CanceledAtUtc\" IS NULL) OR " +
                    "(\"Status\" = 1 AND \"DispatchedByUserId\" IS NOT NULL AND \"DispatchedAtUtc\" IS NOT NULL AND \"CanceledByUserId\" IS NULL AND \"CanceledAtUtc\" IS NULL) OR " +
                    "(\"Status\" = 2 AND \"DispatchedByUserId\" IS NULL AND \"DispatchedAtUtc\" IS NULL AND \"CanceledByUserId\" IS NOT NULL AND \"CanceledAtUtc\" IS NOT NULL)");
            });
            entity.HasKey(item => item.Id);
            entity.HasAlternateKey(item => new { item.CompanyId, item.Id });
            entity.Property(item => item.DestinationName).HasMaxLength(200).IsRequired();
            entity.Property(item => item.DocumentNumber).HasMaxLength(40).IsRequired();
            entity.Property(item => item.Status).HasConversion<int>().IsRequired();
            entity.Property(item => item.Version).IsConcurrencyToken();
            entity.HasOne<Branch>().WithMany()
                .HasForeignKey(item => new { item.CompanyId, item.BranchId })
                .HasPrincipalKey(branch => new { branch.CompanyId, branch.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Branch>().WithMany()
                .HasForeignKey(item => new { item.CompanyId, item.DestinationBranchId })
                .HasPrincipalKey(branch => new { branch.CompanyId, branch.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UserIdentity>().WithMany()
                .HasForeignKey(item => item.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UserIdentity>().WithMany()
                .HasForeignKey(item => item.DispatchedByUserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UserIdentity>().WithMany()
                .HasForeignKey(item => item.CanceledByUserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(item => new { item.CompanyId, item.BranchId, item.OperationId }).IsUnique();
            entity.HasIndex(item => new { item.CompanyId, item.BranchId, item.Status, item.CreatedAtUtc });
            entity.HasMany(item => item.Lines).WithOne()
                .HasForeignKey(line => new { line.CompanyId, line.TransferId })
                .HasPrincipalKey(item => new { item.CompanyId, item.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.Navigation(item => item.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<InventoryTransferLine>(entity =>
        {
            entity.ToTable("transfer_lines", "inventory", table =>
                table.HasCheckConstraint("CK_transfer_lines_quantity", "\"Quantity\" > 0"));
            entity.HasKey(item => item.Id);
            entity.Property(item => item.ProductCode).HasMaxLength(80).IsRequired();
            entity.Property(item => item.ProductName).HasMaxLength(200).IsRequired();
            entity.Property(item => item.Unit).HasMaxLength(24).IsRequired();
            entity.Property(item => item.SaleMode).HasConversion<int>().IsRequired();
            entity.Property(item => item.Quantity).HasPrecision(12, 3);
            entity.HasOne<CatalogProduct>().WithMany()
                .HasForeignKey(item => new { item.CompanyId, item.ProductId })
                .HasPrincipalKey(product => new { product.CompanyId, product.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<InventoryPiece>().WithMany()
                .HasForeignKey(item => item.PieceId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<InventoryMovement>().WithMany()
                .HasForeignKey(item => item.InventoryMovementId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(item => new { item.CompanyId, item.TransferId, item.ProductId });
            entity.HasIndex(item => item.PieceId);
            entity.HasIndex(item => item.InventoryMovementId).IsUnique()
                .HasFilter("\"InventoryMovementId\" IS NOT NULL");
        });

        modelBuilder.Entity<InventoryTransferReceipt>(entity =>
        {
            entity.ToTable("transfer_receipt_documents", "inventory", table =>
            {
                table.HasCheckConstraint("CK_transfer_receipt_documents_status",
                    "\"Status\" IN (0, 1, 2)");
                table.HasCheckConstraint("CK_transfer_receipt_documents_decision",
                    "(\"Status\" = 0 AND \"ApprovedByUserId\" IS NULL AND \"ApprovedAtUtc\" IS NULL AND \"CanceledByUserId\" IS NULL AND \"CanceledAtUtc\" IS NULL) OR " +
                    "(\"Status\" = 1 AND \"ApprovedByUserId\" IS NOT NULL AND \"ApprovedAtUtc\" IS NOT NULL AND \"CanceledByUserId\" IS NULL AND \"CanceledAtUtc\" IS NULL) OR " +
                    "(\"Status\" = 2 AND \"ApprovedByUserId\" IS NULL AND \"ApprovedAtUtc\" IS NULL AND \"CanceledByUserId\" IS NOT NULL AND \"CanceledAtUtc\" IS NOT NULL)");
            });
            entity.HasKey(item => item.Id);
            entity.HasAlternateKey(item => new { item.CompanyId, item.Id });
            entity.Property(item => item.SourceCompanyCode).HasMaxLength(80).IsRequired();
            entity.Property(item => item.SourceBranchName).HasMaxLength(200).IsRequired();
            entity.Property(item => item.SourceBranchKey).HasMaxLength(200).IsRequired();
            entity.Property(item => item.DocumentNumber).HasMaxLength(80).IsRequired();
            entity.Property(item => item.DocumentKey).HasMaxLength(80).IsRequired();
            entity.Property(item => item.ImportedSha256).HasMaxLength(64);
            entity.Property(item => item.Status).HasConversion<int>().IsRequired();
            entity.Property(item => item.Version).IsConcurrencyToken();
            entity.HasOne<Branch>().WithMany()
                .HasForeignKey(item => new { item.CompanyId, item.BranchId })
                .HasPrincipalKey(branch => new { branch.CompanyId, branch.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UserIdentity>().WithMany()
                .HasForeignKey(item => item.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UserIdentity>().WithMany()
                .HasForeignKey(item => item.ApprovedByUserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UserIdentity>().WithMany()
                .HasForeignKey(item => item.CanceledByUserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(item => new { item.CompanyId, item.BranchId, item.OperationId }).IsUnique();
            entity.HasIndex(item => new { item.CompanyId, item.BranchId,
                item.SourceBranchKey, item.DocumentKey }).IsUnique();
            entity.HasIndex(item => new { item.CompanyId, item.BranchId, item.SourceTransferId })
                .IsUnique().HasFilter("\"SourceTransferId\" IS NOT NULL");
            entity.HasIndex(item => new { item.CompanyId, item.BranchId,
                item.Status, item.CreatedAtUtc });
            entity.HasMany(item => item.Lines).WithOne()
                .HasForeignKey(line => new { line.CompanyId, line.ReceiptId })
                .HasPrincipalKey(item => new { item.CompanyId, item.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.Navigation(item => item.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<InventoryTransferReceiptLine>(entity =>
        {
            entity.ToTable("transfer_receipt_lines", "inventory", table =>
            {
                table.HasCheckConstraint("CK_transfer_receipt_lines_quantity",
                    "\"SentQuantity\" BETWEEN 0 AND 100000 AND \"ReceivedQuantity\" BETWEEN 0 AND 100000 AND " +
                    "(\"SaleMode\" <> 1 OR (\"SentQuantity\" = trunc(\"SentQuantity\") AND \"ReceivedQuantity\" = trunc(\"ReceivedQuantity\")))");
                table.HasCheckConstraint("CK_transfer_receipt_lines_difference_status",
                    "\"DifferenceStatus\" IN (0, 1, 2)");
                table.HasCheckConstraint("CK_transfer_receipt_lines_piece",
                    "(\"IsPiece\" = false AND \"SourcePieceId\" IS NULL AND \"BarcodeProfileId\" IS NULL AND \"ExternalIdentifier\" IS NULL) OR " +
                    "(\"IsPiece\" = true AND \"SaleMode\" = 0 AND (\"ReceivedQuantity\" = 0 OR (\"BarcodeProfileId\" IS NOT NULL AND \"ExternalIdentifier\" IS NOT NULL AND \"RawBarcode\" IS NOT NULL)))");
                table.HasCheckConstraint("CK_transfer_receipt_lines_verified",
                    "\"SourcePieceVerified\" = false OR (\"IsPiece\" = true AND \"SourcePieceId\" IS NOT NULL AND \"BarcodeProfileId\" IS NOT NULL)");
            });
            entity.HasKey(item => item.Id);
            entity.Property(item => item.ProductCode).HasMaxLength(80).IsRequired();
            entity.Property(item => item.ProductName).HasMaxLength(200).IsRequired();
            entity.Property(item => item.Unit).HasMaxLength(24).IsRequired();
            entity.Property(item => item.SaleMode).HasConversion<int>().IsRequired();
            entity.Property(item => item.SentQuantity).HasPrecision(12, 3);
            entity.Property(item => item.ReceivedQuantity).HasPrecision(12, 3);
            entity.Property(item => item.SourceSystem).HasMaxLength(120);
            entity.Property(item => item.SourceExternalIdentifier).HasMaxLength(80);
            entity.Property(item => item.SourceRawBarcode).HasMaxLength(80);
            entity.Property(item => item.ReadSourceSystem).HasMaxLength(120);
            entity.Property(item => item.IdentifierField).HasMaxLength(80);
            entity.Property(item => item.ExternalIdentifier).HasMaxLength(80);
            entity.Property(item => item.RawBarcode).HasMaxLength(80);
            entity.Property(item => item.DifferenceStatus).HasConversion<int>().IsRequired();
            entity.Property(item => item.DifferenceReason).HasMaxLength(240);
            entity.HasOne<CatalogProduct>().WithMany()
                .HasForeignKey(item => new { item.CompanyId, item.ProductId })
                .HasPrincipalKey(product => new { product.CompanyId, product.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<BarcodeProfile>().WithMany()
                .HasForeignKey(item => new { item.CompanyId, item.BarcodeProfileId })
                .HasPrincipalKey(profile => new { profile.CompanyId, profile.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<InventoryMovement>().WithMany()
                .HasForeignKey(item => item.InventoryMovementId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<InventoryPiece>().WithMany()
                .HasForeignKey(item => item.InventoryPieceId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UserIdentity>().WithMany()
                .HasForeignKey(item => item.DifferenceResolvedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(item => new { item.CompanyId, item.ReceiptId, item.SourceLineId })
                .IsUnique().HasFilter("\"SourceLineId\" IS NOT NULL");
            entity.HasIndex(item => item.InventoryMovementId).IsUnique()
                .HasFilter("\"InventoryMovementId\" IS NOT NULL");
            entity.HasIndex(item => item.InventoryPieceId).IsUnique()
                .HasFilter("\"InventoryPieceId\" IS NOT NULL");
        });

        modelBuilder.Entity<PhysicalStockCount>(entity =>
        {
            entity.ToTable("physical_count_documents", "inventory", table =>
            {
                table.HasCheckConstraint("CK_physical_count_documents_status",
                    "\"Status\" IN (0, 1, 2, 3, 4)");
                table.HasCheckConstraint("CK_physical_count_documents_decision",
                    "(\"Status\" = 0 AND \"SubmittedByUserId\" IS NULL AND \"DecidedByUserId\" IS NULL) OR " +
                    "(\"Status\" = 1 AND \"SubmittedByUserId\" IS NOT NULL AND \"DecidedByUserId\" IS NULL) OR " +
                    "(\"Status\" IN (2, 3) AND \"SubmittedByUserId\" IS NOT NULL AND \"DecidedByUserId\" IS NOT NULL AND \"DecisionReason\" IS NOT NULL) OR " +
                    "(\"Status\" = 4 AND \"SubmittedByUserId\" IS NULL AND \"DecidedByUserId\" IS NOT NULL)");
            });
            entity.HasKey(item => item.Id);
            entity.HasAlternateKey(item => new { item.CompanyId, item.Id });
            entity.Property(item => item.Status).HasConversion<int>().IsRequired();
            entity.Property(item => item.Version).IsConcurrencyToken();
            entity.Property(item => item.DecisionReason).HasMaxLength(240);
            entity.HasOne<Branch>().WithMany()
                .HasForeignKey(item => new { item.CompanyId, item.BranchId })
                .HasPrincipalKey(branch => new { branch.CompanyId, branch.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UserIdentity>().WithMany()
                .HasForeignKey(item => item.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UserIdentity>().WithMany()
                .HasForeignKey(item => item.SubmittedByUserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UserIdentity>().WithMany()
                .HasForeignKey(item => item.DecidedByUserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(item => new { item.CompanyId, item.BranchId, item.OperationId })
                .IsUnique();
            entity.HasIndex(item => new { item.CompanyId, item.BranchId,
                item.Status, item.CreatedAtUtc });
            entity.HasMany(item => item.Lines).WithOne()
                .HasForeignKey(line => new { line.CompanyId, line.CountId })
                .HasPrincipalKey(item => new { item.CompanyId, item.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.Navigation(item => item.Lines)
                .UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<PhysicalStockCountLine>(entity =>
        {
            entity.ToTable("physical_count_lines", "inventory", table =>
            {
                table.HasCheckConstraint("CK_physical_count_lines_counted",
                    "\"CountedQuantity\" BETWEEN 0 AND 100000 AND " +
                    "(\"SaleMode\" <> 1 OR \"CountedQuantity\" = trunc(\"CountedQuantity\"))");
                table.HasCheckConstraint("CK_physical_count_lines_policy",
                    "\"Policy\" IN (0, 1)");
            });
            entity.HasKey(item => item.Id);
            entity.Property(item => item.ProductCode).HasMaxLength(80).IsRequired();
            entity.Property(item => item.ProductName).HasMaxLength(200).IsRequired();
            entity.Property(item => item.AnatomicalGroup).HasMaxLength(120);
            entity.Property(item => item.Unit).HasMaxLength(24).IsRequired();
            entity.Property(item => item.SaleMode).HasConversion<int>().IsRequired();
            entity.Property(item => item.Policy).HasConversion<int>().IsRequired();
            entity.Property(item => item.CountedQuantity).HasPrecision(12, 3);
            entity.Property(item => item.SystemOnHand).HasPrecision(12, 3);
            entity.Property(item => item.SystemReserved).HasPrecision(12, 3);
            entity.Property(item => item.SystemProtectedOnHand).HasPrecision(12, 3);
            entity.Property(item => item.SystemProtectedReserved).HasPrecision(12, 3);
            entity.Property(item => item.SystemQuarantined).HasPrecision(12, 3);
            entity.Ignore(item => item.Delta);
            entity.HasOne<CatalogProduct>().WithMany()
                .HasForeignKey(item => new { item.CompanyId, item.ProductId })
                .HasPrincipalKey(product => new { product.CompanyId, product.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UserIdentity>().WithMany()
                .HasForeignKey(item => item.CountedByUserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<InventoryMovement>().WithMany()
                .HasForeignKey(item => item.InventoryMovementId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(item => new { item.CompanyId, item.CountId, item.ProductId })
                .IsUnique();
            entity.HasIndex(item => item.InventoryMovementId).IsUnique()
                .HasFilter("\"InventoryMovementId\" IS NOT NULL");
        });

        modelBuilder.Entity<ProductionClassifier>(entity =>
        {
            entity.ToTable("production_classifiers", "inventory");
            entity.HasKey(item => item.Id);
            entity.HasAlternateKey(item => new { item.CompanyId, item.Id });
            entity.Property(item => item.Name).HasMaxLength(120).IsRequired();
            entity.Property(item => item.NormalizedName).HasMaxLength(120).IsRequired();
            entity.HasOne<Company>().WithMany().HasForeignKey(item => item.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(item => new { item.CompanyId, item.NormalizedName }).IsUnique();
        });

        modelBuilder.Entity<ProductionOrder>(entity =>
        {
            entity.ToTable("production_orders", "inventory", table =>
            {
                table.HasCheckConstraint("CK_production_orders_kind", "\"Kind\" IN (0, 1)");
                table.HasCheckConstraint("CK_production_orders_status", "\"Status\" IN (0, 1, 2)");
                table.HasCheckConstraint("CK_production_orders_type",
                    "(\"Kind\" = 0 AND \"ClassifierId\" IS NOT NULL AND \"CorrectsOrderId\" IS NULL) OR " +
                    "(\"Kind\" = 1 AND \"ClassifierId\" IS NULL AND \"CorrectsOrderId\" IS NOT NULL)");
                table.HasCheckConstraint("CK_production_orders_decision",
                    "(\"Status\" = 0 AND \"ClosedByUserId\" IS NULL AND \"ClosedAtUtc\" IS NULL AND \"CanceledByUserId\" IS NULL AND \"CanceledAtUtc\" IS NULL) OR " +
                    "(\"Status\" = 1 AND \"ClosedByUserId\" IS NOT NULL AND \"ClosedAtUtc\" IS NOT NULL AND \"CanceledByUserId\" IS NULL AND \"CanceledAtUtc\" IS NULL) OR " +
                    "(\"Status\" = 2 AND \"ClosedByUserId\" IS NULL AND \"ClosedAtUtc\" IS NULL AND \"CanceledByUserId\" IS NOT NULL AND \"CanceledAtUtc\" IS NOT NULL)");
                table.HasCheckConstraint("CK_production_orders_waste",
                    "\"ReportedWasteKg\" BETWEEN 0 AND 100000");
            });
            entity.HasKey(item => item.Id);
            entity.HasAlternateKey(item => new { item.CompanyId, item.Id });
            entity.Property(item => item.Kind).HasConversion<int>().IsRequired();
            entity.Property(item => item.Status).HasConversion<int>().IsRequired();
            entity.Property(item => item.Version).IsConcurrencyToken();
            entity.Property(item => item.ReportedWasteKg).HasPrecision(12, 3);
            entity.Property(item => item.WasteReason).HasMaxLength(240).IsRequired();
            entity.Ignore(item => item.InputMassKg);
            entity.Ignore(item => item.OutputMassKg);
            entity.Ignore(item => item.MassDifferenceKg);
            entity.HasOne<Branch>().WithMany()
                .HasForeignKey(item => new { item.CompanyId, item.BranchId })
                .HasPrincipalKey(branch => new { branch.CompanyId, branch.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ProductionClassifier>().WithMany()
                .HasForeignKey(item => new { item.CompanyId, item.ClassifierId })
                .HasPrincipalKey(item => new { item.CompanyId, item.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ProductionOrder>().WithMany()
                .HasForeignKey(item => new { item.CompanyId, item.CorrectsOrderId })
                .HasPrincipalKey(item => new { item.CompanyId, item.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UserIdentity>().WithMany().HasForeignKey(item => item.CreatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UserIdentity>().WithMany().HasForeignKey(item => item.ClosedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UserIdentity>().WithMany().HasForeignKey(item => item.CanceledByUserId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(item => new { item.CompanyId, item.BranchId, item.OperationId })
                .IsUnique();
            entity.HasIndex(item => new { item.CompanyId, item.BranchId,
                item.Status, item.CreatedAtUtc });
            entity.HasMany(item => item.Lines).WithOne()
                .HasForeignKey(line => new { line.CompanyId, line.OrderId })
                .HasPrincipalKey(item => new { item.CompanyId, item.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.Navigation(item => item.Lines)
                .UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<ProductionMaterialLine>(entity =>
        {
            entity.ToTable("production_lines", "inventory", table =>
            {
                table.HasCheckConstraint("CK_production_lines_direction", "\"Direction\" IN (0, 1)");
                table.HasCheckConstraint("CK_production_lines_quantity",
                    "\"Quantity\" > 0 AND \"MassKg\" > 0 AND " +
                    "(\"SaleMode\" <> 1 OR \"Quantity\" = trunc(\"Quantity\")) AND " +
                    "(\"SaleMode\" <> 0 OR \"Quantity\" = \"MassKg\")");
                table.HasCheckConstraint("CK_production_lines_piece",
                    "(\"InputPieceId\" IS NULL OR \"Direction\" = 0) AND " +
                    "((\"OutputBarcodeProfileId\" IS NULL AND " +
                    "\"OutputSourceSystem\" IS NULL AND \"OutputExternalIdentifier\" IS NULL AND " +
                    "\"OutputRawBarcode\" IS NULL AND \"OutputIdentifierField\" IS NULL) OR " +
                    "(\"OutputBarcodeProfileId\" IS NOT NULL AND \"Direction\" = 1 AND " +
                    "\"OutputSourceSystem\" IS NOT NULL AND \"OutputExternalIdentifier\" IS NOT NULL AND " +
                    "\"OutputRawBarcode\" IS NOT NULL AND \"OutputIdentifierField\" IS NOT NULL))");
            });
            entity.HasKey(item => item.Id);
            entity.Property(item => item.ProductCode).HasMaxLength(80).IsRequired();
            entity.Property(item => item.ProductName).HasMaxLength(200).IsRequired();
            entity.Property(item => item.Unit).HasMaxLength(24).IsRequired();
            entity.Property(item => item.SaleMode).HasConversion<int>().IsRequired();
            entity.Property(item => item.Direction).HasConversion<int>().IsRequired();
            entity.Property(item => item.Quantity).HasPrecision(12, 3);
            entity.Property(item => item.MassKg).HasPrecision(12, 3);
            entity.Property(item => item.OutputSourceSystem).HasMaxLength(120);
            entity.Property(item => item.OutputExternalIdentifier).HasMaxLength(80);
            entity.Property(item => item.OutputRawBarcode).HasMaxLength(80);
            entity.Property(item => item.OutputIdentifierField).HasMaxLength(80);
            entity.HasOne<CatalogProduct>().WithMany()
                .HasForeignKey(item => new { item.CompanyId, item.ProductId })
                .HasPrincipalKey(product => new { product.CompanyId, product.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<InventoryPiece>().WithMany().HasForeignKey(item => item.InputPieceId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<InventoryPiece>().WithMany().HasForeignKey(item => item.OutputPieceId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<BarcodeProfile>().WithMany()
                .HasForeignKey(item => item.OutputBarcodeProfileId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<InventoryMovement>().WithMany()
                .HasForeignKey(item => item.InventoryMovementId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(item => new { item.CompanyId, item.OrderId, item.InputPieceId })
                .IsUnique().HasFilter("\"InputPieceId\" IS NOT NULL");
            entity.HasIndex(item => new { item.CompanyId, item.OutputSourceSystem,
                item.OutputExternalIdentifier });
            entity.HasIndex(item => item.InventoryMovementId).IsUnique()
                .HasFilter("\"InventoryMovementId\" IS NOT NULL");
            entity.HasIndex(item => item.OutputPieceId).IsUnique()
                .HasFilter("\"OutputPieceId\" IS NOT NULL");
        });

        modelBuilder.Entity<CashierShift>(entity =>
        {
            entity.ToTable("cashier_shifts", "payments_cash", table =>
            {
                table.HasCheckConstraint("CK_cashier_shifts_opening_cash_nonnegative", "\"OpeningCash\" >= 0");
                table.HasCheckConstraint("CK_cashier_shifts_status", "\"Status\" IN (0, 1)");
            });
            entity.HasKey(shift => shift.Id);
            entity.HasAlternateKey(shift => new { shift.CompanyId, shift.Id });
            entity.Property(shift => shift.OpeningCash).HasPrecision(12, 2);
            entity.Property(shift => shift.Status).HasConversion<int>().IsRequired();
            entity.HasOne<Branch>().WithMany()
                .HasForeignKey(shift => new { shift.CompanyId, shift.BranchId })
                .HasPrincipalKey(branch => new { branch.CompanyId, branch.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UserIdentity>().WithMany().HasForeignKey(shift => shift.CashierId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<PosTerminal>().WithMany()
                .HasForeignKey(shift => new { shift.CompanyId, shift.BranchId, shift.PosTerminalId })
                .HasPrincipalKey(terminal => new { terminal.CompanyId, terminal.BranchId, terminal.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(shift => new { shift.CompanyId, shift.BranchId, shift.CashierId })
                .IsUnique().HasFilter("\"Status\" = 0");
            entity.HasIndex(shift => new { shift.CompanyId, shift.BranchId, shift.PosTerminalId })
                .IsUnique().HasFilter("\"Status\" = 0 AND \"PosTerminalId\" IS NOT NULL");
            entity.HasIndex(shift => new { shift.CompanyId, shift.OpenedAtUtc });
            entity.HasIndex(shift => new { shift.CompanyId, shift.BranchId, shift.PosTerminalId, shift.OpenedAtUtc });
        });

        modelBuilder.Entity<ShiftClosingReport>(entity =>
        {
            entity.ToTable("shift_closing_reports", "payments_cash");
            entity.HasKey(report => report.CashierShiftId);
            entity.Property(report => report.SnapshotJson).HasColumnType("jsonb").IsRequired();
            entity.HasOne<CashierShift>().WithOne()
                .HasForeignKey<ShiftClosingReport>(report => new { report.CompanyId, report.CashierShiftId })
                .HasPrincipalKey<CashierShift>(shift => new { shift.CompanyId, shift.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(report => new { report.CompanyId, report.CreatedAtUtc });
        });
    }
}
