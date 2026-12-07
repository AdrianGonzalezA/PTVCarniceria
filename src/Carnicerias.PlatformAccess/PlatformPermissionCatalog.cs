namespace Carnicerias.PlatformAccess;

public static class PlatformPermissionCatalog
{
    public const string UsersManage = "platform.users.manage";
    public const string RolesManage = "platform.roles.manage";
    public const string AssignmentsManage = "platform.assignments.manage";
    public const string InventoryStockManage = "inventory.stock.manage";
    public const string InventoryReceiptsManage = "inventory.receipts.manage";
    public const string InventoryTransfersManage = "inventory.transfers.manage";
    public const string CatalogManage = "catalog.manage";
    public const string OrganizationManage = "organization.manage";
    public const string PosSalesReturn = "pos.sales.return";
    public const string PosAccountCharge = "pos.account.charge";
    public const string PosAccountCorrect = "pos.account.correct";
    public const string PosDiscountApply = "pos.discount.apply";
    public const string CashWithdrawalApprove = "cash.withdrawal.approve";
    public const string PosScaleOverride = "pos.scale.override";
    public const string ProductionOperate = "production.operate";

    public static IReadOnlyCollection<PermissionDefinition> CreateDefaultPermissions() =>
    [
        new PermissionDefinition(UsersManage, "Administrar usuarios de la plataforma"),
        new PermissionDefinition(RolesManage, "Administrar roles y permisos de la plataforma"),
        new PermissionDefinition(AssignmentsManage, "Administrar asignaciones de usuarios"),
        new PermissionDefinition(InventoryStockManage, "Administrar existencias de sucursal"),
        new PermissionDefinition(InventoryReceiptsManage, "Registrar y confirmar recepciones de mercadería"),
        new PermissionDefinition(InventoryTransfersManage, "Preparar y despachar transferencias por remito"),
        new PermissionDefinition(CatalogManage, "Administrar el catálogo de productos y precios"),
        new PermissionDefinition(OrganizationManage, "Administrar empresas, sucursales y terminales"),
        new PermissionDefinition(PosSalesReturn, "Registrar devoluciones, notas de crédito y reintegros de ventas"),
        new PermissionDefinition(PosAccountCharge, "Cargar el saldo de una venta a la cuenta corriente de un cliente"),
        new PermissionDefinition(PosAccountCorrect, "Corregir cobranzas de cuenta corriente con constancia interna"),
        new PermissionDefinition(PosDiscountApply, "Aplicar descuentos comerciales al ticket"),
        new PermissionDefinition(CashWithdrawalApprove, "Aprobar o rechazar retiros extraordinarios de efectivo"),
        new PermissionDefinition(PosScaleOverride, "Autorizar por PIN un peso manual cuando falla la balanza de caja"),
        new PermissionDefinition(ProductionOperate, "Operar órdenes de producción")
    ];
}
