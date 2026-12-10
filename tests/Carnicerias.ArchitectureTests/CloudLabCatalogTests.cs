using Carnicerias.Bootstrap;
using Carnicerias.Infrastructure;
using Carnicerias.Domain.Sales;

namespace Carnicerias.ArchitectureTests;

public sealed class CloudLabCatalogTests
{
    private static CloudLabCatalog Valid()
    {
        var category = Guid.NewGuid(); var product = Guid.NewGuid(); var tax = Guid.NewGuid();
        return new("test", [new(category, "Vacuna", StockCountPolicy.TheoreticalStock)],
            [new(product, category, "10000", "Asado", "kg", ProductSaleMode.Weight, null, true, null, null, "10000")],
            [], [new(tax, "IVA105", "IVA 10,5%", TaxKind.Vat, 10.5m)],
            [new(product, SaleTaxTreatment.Taxed, 10.5m, tax)], [new(product, 10000m)]);
    }

    [Fact]
    public void CompleteCatalogCanBeProvisioned() => Valid().Validate();

    [Fact]
    public void MissingPriceIsRejectedBeforeWriting()
        => Assert.Throws<InvalidOperationException>(() => (Valid() with { Prices = [] }).Validate());

    [Fact]
    public void MissingTaxAssignmentIsRejectedBeforeWriting()
        => Assert.Throws<InvalidOperationException>(() => (Valid() with { Rules = [] }).Validate());

    [Fact]
    public void MismatchedTaxCatalogRateIsRejected()
    {
        var catalog = Valid();
        catalog = catalog with { Rules = [catalog.Rules[0] with { RatePercent = 21m }] };
        Assert.Throws<InvalidOperationException>(() => catalog.Validate());
    }

    [Fact]
    public void AmbiguousProductCodeIsRejected()
    {
        var catalog = Valid();
        catalog = catalog with { Products = [catalog.Products[0], catalog.Products[0] with { Id = Guid.NewGuid() }] };
        Assert.Throws<InvalidOperationException>(() => catalog.Validate());
    }

    [Fact]
    public void PostgresEnumNamesAreAcceptedAlongsideNumericEnums()
    {
        var catalog = Valid();
        catalog = catalog with { Codes = [new(catalog.Products[0].Id, "ALT10000", ProductCodeKind.SaleAlternative, null)] };
        var json = System.Text.Json.Nodes.JsonNode.Parse(System.Text.Json.JsonSerializer.Serialize(catalog))!;
        json["Codes"]![0]!["Kind"] = "SaleAlternative";
        CloudLabCatalog.Parse(json.ToJsonString()).Validate();
    }
}
