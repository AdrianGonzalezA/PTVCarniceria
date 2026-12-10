using Carnicerias.Api.Cloud;
namespace Carnicerias.ArchitectureTests;
public sealed class SaasMicrositeTests
{
    [Fact]
    public void CompanyHtmlKeepsNavigationInsideItsOwnMicrosite()
    {
        var html=CloudCompanyMicrosites.RenderIndex("<html><base href=\"/\"><app-root></app-root></html>","PILOTO");
        Assert.Contains("<base href=\"/empresas/PILOTO/\">",html,StringComparison.Ordinal);
        Assert.DoesNotContain("<base href=\"/\">",html,StringComparison.Ordinal);
    }
    [Fact]
    public void ProductionMinifierSelfClosingBaseIsAccepted()
    {
        var html=CloudCompanyMicrosites.RenderIndex("<html><base href=\"/\"/><app-root></app-root></html>","PILOTO");
        Assert.Contains("<base href=\"/empresas/PILOTO/\">",html,StringComparison.Ordinal);
    }
    [Theory]
    [InlineData("OTHER/../../admin")]
    [InlineData("piloto")]
    [InlineData("\" onload=\"bad")]
    public void CompanyHtmlRejectsNonCanonicalCode(string code)
        =>Assert.Throws<ArgumentException>(()=>CloudCompanyMicrosites.RenderIndex("<base href=\"/\">",code));
}
