using System.Net;
using System.Reflection;
using System.Text;
using Carnicerias.Api.Fiscal;
using Carnicerias.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;

namespace Carnicerias.ArchitectureTests;
public sealed class FiscalCaeRecoveryTests
{
    [Fact]
    public async Task KeepsAnUncertainAttemptPendingWhenOnlyTheRemoteHeaderMatches()
    {
        var attempt=new FiscalDocument(Guid.NewGuid(),Guid.NewGuid(),"30710106513",99,1,37,
            new DateOnly(2026,12,11),39693.20m,80,20000000001,DateTimeOffset.UtcNow.AddMinutes(-10));
        attempt.RequireReconciliation();
        var save=new SuppressWrites();
        var options=new DbContextOptionsBuilder<PlatformAccessDbContext>()
            .UseNpgsql("Host=127.0.0.1;Port=1;Database=unused;Username=unused").AddInterceptors(save).Options;
        await using var db=new PlatformAccessDbContext(options);
        var handler=new ConsultationOnly();using var http=new HttpClient(handler);
        var method=typeof(FiscalDocumentEndpoints).GetMethod("ReconcileAsync",BindingFlags.Static|BindingFlags.NonPublic)!;
        var task=(Task<bool>)method.Invoke(null,[attempt,db,new ArcaWsfeClient(http),new ArcaAccessTicket("test","test","30710106513"),TimeProvider.System,NullLogger.Instance,CancellationToken.None])!;
        Assert.False(await task);
        Assert.Equal(FiscalDocumentStatus.NeedsReconciliation,attempt.Status);
        Assert.Null(attempt.Cae);
        Assert.Equal(37,attempt.Number);Assert.Equal(0,save.Calls);
        Assert.Equal(1,handler.Calls);
    }
    [Fact]
    public void RefusesTheIssuerAsRecipientBeforeIssuingAnotherCae()
    {
        var choice=SaleDocumentChoice.Create("electronicInvoice","registered","RI","30710106513","Dirección",121m);
        var sale=new ConfirmedSale(Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),121m,new string('a',64),DateTimeOffset.UtcNow,documentChoice:choice);
        var error=Assert.Throws<FiscalSaleNotReadyException>(()=>FiscalRequestBuilder.Build(sale,99,41,new DateOnly(2026,12,11),"30710106513"));
        Assert.Equal("FISCAL_RECEIVER_IS_ISSUER",error.Code);
    }
    private sealed class SuppressWrites:SaveChangesInterceptor
    {
        public int Calls{get;private set;}
        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData,InterceptionResult<int> result,CancellationToken cancellationToken=default)
        {Calls++;return ValueTask.FromResult(InterceptionResult<int>.SuppressWithResult(1));}
    }
    private sealed class ConsultationOnly:HttpMessageHandler
    {
        public int Calls{get;private set;}
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken cancellationToken)
        {
            var body=await request.Content!.ReadAsStringAsync(cancellationToken);
            Assert.Contains("FECompConsultar",body);Assert.DoesNotContain("FECAESolicitar",body);Calls++;
            const string xml="""
            <soap:Envelope xmlns:soap="http://schemas.xmlsoap.org/soap/envelope/"><soap:Body><FECompConsultarResponse xmlns="http://ar.gov.afip.dif.FEV1/"><FECompConsultarResult><ResultGet>
            <ImpTotal>39693.20</ImpTotal><Resultado>A</Resultado><CodAutorizacion>12345678901234</CodAutorizacion><EmisionTipo>CAE</EmisionTipo><DocTipo>80</DocTipo><DocNro>20000000001</DocNro><CbteFch>20261211</CbteFch><PtoVta>99</PtoVta><CbteTipo>1</CbteTipo><CbteDesde>37</CbteDesde><CbteHasta>37</CbteHasta><FchVto>20261221</FchVto>
            </ResultGet></FECompConsultarResult></FECompConsultarResponse></soap:Body></soap:Envelope>
            """;
            return new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent(xml,Encoding.UTF8,"text/xml")};
        }
    }
}
