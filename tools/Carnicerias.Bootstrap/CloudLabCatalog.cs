using System.Text.Json;
using System.Text.Json.Serialization;
using Carnicerias.Domain.Sales;
using Carnicerias.Infrastructure;

namespace Carnicerias.Bootstrap;

public sealed record CloudLabCategory(Guid Id, string Name, StockCountPolicy CountPolicy);
public sealed record CloudLabProduct(Guid Id, Guid CategoryId, string Code, string Name, string Unit,
    ProductSaleMode SaleMode, decimal? Cost, bool AllowSaleWithoutStock, StockCountPolicy? CountPolicyOverride,
    string? AnatomicalGroup, string? ScalePlu);
public sealed record CloudLabCode(Guid ProductId, string Code, ProductCodeKind Kind, int? UnitsPerPackage);
public sealed record CloudLabTax(Guid Id, string Code, string Name, TaxKind Kind, decimal RatePercent);
public sealed record CloudLabRule(Guid ProductId, SaleTaxTreatment Treatment, decimal RatePercent, Guid? TaxCatalogEntryId);
public sealed record CloudLabPrice(Guid ProductId, decimal Amount);

public sealed record CloudLabCatalog(string Source, IReadOnlyList<CloudLabCategory> Categories,
    IReadOnlyList<CloudLabProduct> Products, IReadOnlyList<CloudLabCode> Codes,
    IReadOnlyList<CloudLabTax> Taxes, IReadOnlyList<CloudLabRule> Rules, IReadOnlyList<CloudLabPrice> Prices)
{
    private static readonly JsonSerializerOptions CatalogJson = new() { Converters = { new JsonStringEnumConverter() } };

    public static CloudLabCatalog Parse(string json) => JsonSerializer.Deserialize<CloudLabCatalog>(json, CatalogJson)
        ?? throw new InvalidOperationException("Catálogo inválido.");

    public void Validate()
    {
        if (Categories is null || Products is null || Codes is null || Taxes is null || Rules is null || Prices is null ||
            Products.Count == 0 || Categories.Select(c => c.Id).Distinct().Count() != Categories.Count ||
            Products.Select(p => p.Id).Distinct().Count() != Products.Count ||
            Taxes.Select(t => t.Id).Distinct().Count() != Taxes.Count)
            throw new InvalidOperationException("Catálogo vacío o con identificadores duplicados.");
        var categories = Categories.Select(c => c.Id).ToHashSet();
        var products = Products.Select(p => p.Id).ToHashSet();
        var taxes = Taxes.ToDictionary(t => t.Id);
        if (Products.Any(p => p.Id == Guid.Empty || !categories.Contains(p.CategoryId)) ||
            Codes.Any(c => !products.Contains(c.ProductId)) ||
            Rules.Any(r => !products.Contains(r.ProductId)) || Prices.Any(p => !products.Contains(p.ProductId)) ||
            Products.Any(p => Prices.Count(x => x.ProductId == p.Id && x.Amount > 0) != 1 ||
                              Rules.Count(x => x.ProductId == p.Id) != 1) ||
            Prices.Count != Products.Count ||
            Rules.Any(r => r.TaxCatalogEntryId is Guid id &&
                (!taxes.TryGetValue(id, out var tax) || tax.Kind != TaxKind.Vat || tax.RatePercent != r.RatePercent)))
            throw new InvalidOperationException("Faltan referencias, precios o impuestos del catálogo.");
        var allCodes = Products.Select(p => (p.Id, p.Code)).Concat(Codes.Select(c => (Id: c.ProductId, c.Code)));
        if (allCodes.GroupBy(x => x.Code.Trim().ToUpperInvariant()).Any(g => g.Select(x => x.Id).Distinct().Count() > 1))
            throw new InvalidOperationException("Código de producto ambiguo.");
    }
}
