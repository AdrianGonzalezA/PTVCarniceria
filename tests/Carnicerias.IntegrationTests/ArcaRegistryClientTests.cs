using System.Net;
using System.Text;
using System.Xml.Linq;
using Carnicerias.Api.Customers;
using Carnicerias.Api.Fiscal;

namespace Carnicerias.IntegrationTests;

public sealed class ArcaRegistryClientTests
{
    private const string Cuit = "20164755100";
    private static readonly ArcaAccessTicket Ticket = new("token<&", "sign", Cuit);

    [Fact]
    public async Task SendsHomologationRequestAndMapsActiveRegisteredTaxpayer()
    {
        var handler = new Handler(Response("<datosRegimenGeneral><impuesto>" +
            "<idImpuesto>30</idImpuesto><estadoImpuesto>AC</estadoImpuesto>" +
            "</impuesto></datosRegimenGeneral>"));
        var person = await new ArcaRegistryClient(new HttpClient(handler))
            .GetPersonAsync(Ticket, Cuit);

        Assert.Equal("https://awshomo.arca.gob.ar/sr-padron/webservices/personaServiceA5",
            handler.Url);
        var request = XDocument.Parse(handler.Body);
        Assert.Equal("getPersona_v2", request.Descendants()
            .Single(item => item.Name.LocalName == "getPersona_v2").Name.LocalName);
        Assert.Equal("token<&", request.Descendants()
            .Single(item => item.Name.LocalName == "token").Value);
        Assert.Equal(Cuit, request.Descendants()
            .Single(item => item.Name.LocalName == "idPersona").Value);
        Assert.NotNull(person);
        Assert.Equal("GARCIA ANA", person.Name);
        Assert.Equal("SAN MANUEL 9", person.Address);
        Assert.Equal("SAN MANUEL", person.Locality);
        Assert.Equal("BUENOS AIRES", person.Province);
        Assert.Equal("registered", person.TaxStatus);
    }

    [Fact]
    public async Task MapsSmallTaxpayerOnlyWhenMonotributoIsActiveAndUnambiguous()
    {
        var client = new ArcaRegistryClient(new HttpClient(new Handler(Response(
            "<datosMonotributo><impuesto><idImpuesto>20</idImpuesto>" +
            "<estadoImpuesto>AC</estadoImpuesto></impuesto></datosMonotributo>"))));
        var person = await client.GetPersonAsync(Ticket, Cuit);
        Assert.Equal("smallTaxpayer", person?.TaxStatus);

        var ambiguous = new ArcaRegistryClient(new HttpClient(new Handler(Response(
            "<datosRegimenGeneral><impuesto><idImpuesto>30</idImpuesto>" +
            "<estadoImpuesto>AC</estadoImpuesto></impuesto></datosRegimenGeneral>" +
            "<datosMonotributo><impuesto><idImpuesto>20</idImpuesto>" +
            "<estadoImpuesto>AC</estadoImpuesto></impuesto></datosMonotributo>"))));
        Assert.Null((await ambiguous.GetPersonAsync(Ticket, Cuit))?.TaxStatus);
    }

    [Fact]
    public async Task OppositeRegimeErrorDoesNotHideActiveIvaRegistration()
    {
        var response = Response("<datosRegimenGeneral><impuesto>" +
            "<idImpuesto>30</idImpuesto><estadoImpuesto>AC</estadoImpuesto>" +
            "</impuesto></datosRegimenGeneral>" +
            "<errorMonotributo><mensaje>No cumple con las condiciones para enviar datos monotributo</mensaje>" +
            "</errorMonotributo>");
        var person = await new ArcaRegistryClient(new HttpClient(new Handler(response)))
            .GetPersonAsync(Ticket, Cuit);

        Assert.Equal("registered", person?.TaxStatus);
    }

    [Fact]
    public async Task OppositeRegimeErrorDoesNotHideActiveMonotributoRegistration()
    {
        var response = Response("<datosMonotributo><impuesto>" +
            "<idImpuesto>20</idImpuesto><estadoImpuesto>AC</estadoImpuesto>" +
            "</impuesto></datosMonotributo>" +
            "<errorRegimenGeneral><mensaje>No cumple con las condiciones para enviar datos del regimen general</mensaje>" +
            "</errorRegimenGeneral>");
        var person = await new ArcaRegistryClient(new HttpClient(new Handler(response)))
            .GetPersonAsync(Ticket, Cuit);

        Assert.Equal("smallTaxpayer", person?.TaxStatus);
    }

    [Fact]
    public async Task MapsActiveIvaExemptionWithoutGuessingOtherStatuses()
    {
        var response = Response("<datosRegimenGeneral><impuesto>" +
            "<idImpuesto>32</idImpuesto><estadoImpuesto>AC</estadoImpuesto>" +
            "</impuesto></datosRegimenGeneral>");
        var person = await new ArcaRegistryClient(new HttpClient(new Handler(response)))
            .GetPersonAsync(Ticket, Cuit);

        Assert.Equal("exempt", person?.TaxStatus);
    }

    [Fact]
    public async Task LeavesConflictingActiveIvaRegistrationsUnresolved()
    {
        var response = Response("<datosRegimenGeneral>" +
            "<impuesto><idImpuesto>30</idImpuesto><estadoImpuesto>AC</estadoImpuesto></impuesto>" +
            "<impuesto><idImpuesto>32</idImpuesto><estadoImpuesto>AC</estadoImpuesto></impuesto>" +
            "</datosRegimenGeneral>");
        var lookup = await new ArcaRegistryClient(new HttpClient(new Handler(response)))
            .LookupAsync(Ticket, Cuit);

        Assert.Null(lookup.Person?.TaxStatus);
        Assert.Contains("más de una condición fiscal activa", lookup.Detail);
    }

    [Fact]
    public async Task ExplainsMissingActiveFiscalRegistrationWithoutInventingOne()
    {
        var lookup = await new ArcaRegistryClient(new HttpClient(new Handler(Response(""))))
            .LookupAsync(Ticket, Cuit);

        Assert.NotNull(lookup.Person);
        Assert.Null(lookup.Person.TaxStatus);
        Assert.Contains("no informó IVA, IVA exento ni monotributo activos", lookup.Detail);
    }

    [Fact]
    public async Task RejectsForeignCuitAndUnsafeXmlWithoutExposingResponse()
    {
        var foreign = new ArcaRegistryClient(new HttpClient(new Handler(Response("", "20999999999"))));
        Assert.Null(await foreign.GetPersonAsync(Ticket, Cuit));

        var unsafeClient = new ArcaRegistryClient(new HttpClient(new Handler(
            "<!DOCTYPE x [<!ENTITY secret SYSTEM 'file:///C:/secret'>]><x>&secret;</x>")));
        var error = await Assert.ThrowsAnyAsync<Exception>(() =>
            unsafeClient.GetPersonAsync(Ticket, Cuit));
        Assert.DoesNotContain("C:/secret", error.ToString());
    }

    [Theory]
    [InlineData("No existe persona con ese Id", ArcaRegistryUnavailability.NotFound)]
    [InlineData("No se puede emitir la constancia", ArcaRegistryUnavailability.ConstanciaUnavailable)]
    public async Task DistinguishesMissingTaxpayerFromUnavailableConstancia(
        string message, ArcaRegistryUnavailability expected)
    {
        var response = Response($"<errorConstancia><idPersona>{Cuit}</idPersona>" +
            $"<error>{message}</error></errorConstancia>");
        var lookup = await new ArcaRegistryClient(new HttpClient(new Handler(response)))
            .LookupAsync(Ticket, Cuit);

        Assert.Null(lookup.Person);
        Assert.Equal(expected, lookup.Unavailability);
        Assert.Equal(message, lookup.Detail);
    }

    [Fact]
    public async Task DoesNotExposeOversizedRegistryErrorText()
    {
        var response = Response($"<errorConstancia><error>{new string('X', 201)}</error></errorConstancia>");
        var lookup = await new ArcaRegistryClient(new HttpClient(new Handler(response)))
            .LookupAsync(Ticket, Cuit);

        Assert.Equal(ArcaRegistryUnavailability.ConstanciaUnavailable, lookup.Unavailability);
        Assert.Null(lookup.Detail);
    }

    [Fact]
    public async Task DistinguishesInactiveTaxpayerFromMissingTaxpayer()
    {
        var response = Response("").Replace("<estadoClave>ACTIVO</estadoClave>",
            "<estadoClave>INACTIVO</estadoClave>", StringComparison.Ordinal);
        var lookup = await new ArcaRegistryClient(new HttpClient(new Handler(response)))
            .LookupAsync(Ticket, Cuit);

        Assert.Null(lookup.Person);
        Assert.Equal(ArcaRegistryUnavailability.Inactive, lookup.Unavailability);
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData("20164755100", true)]
    [InlineData("20164755101", false)]
    [InlineData("20-16475510-0", false)]
    public void ValidatesCuitDigit(string? cuit, bool expected) =>
        Assert.Equal(expected, FiscalCuit.IsValid(cuit));

    [Fact]
    public async Task ProductionLookupUsesRealRegistryAndMarksSnapshotEnvironment()
    {
        var handler = new Handler(Response("<datosRegimenGeneral><impuesto><idImpuesto>30</idImpuesto><estadoImpuesto>AC</estadoImpuesto></impuesto></datosRegimenGeneral>"));
        var lookup = await new ArcaRegistryClient(new HttpClient(handler)).LookupProductionAsync(Ticket, Cuit);
        Assert.Equal("https://aws.arca.gob.ar/sr-padron/webservices/personaServiceA5", handler.Url);
        using var snapshot = System.Text.Json.JsonDocument.Parse(lookup.Person!.RegistryDataJson!);
        Assert.Equal("production", snapshot.RootElement.GetProperty("environment").GetString());
        Assert.DoesNotContain("token<&", lookup.Person.RegistryDataJson);
        var homologation = await new ArcaRegistryClient(new HttpClient(handler)).LookupAsync(Ticket, Cuit);
        Assert.Contains("awshomo.arca.gob.ar", handler.Url);
        using var homoSnapshot = System.Text.Json.JsonDocument.Parse(homologation.Person!.RegistryDataJson!);
        Assert.Equal("homologation", homoSnapshot.RootElement.GetProperty("environment").GetString());
    }

    private static string Response(string tax, string? cuit = null) => $"""
        <soap:Envelope xmlns:soap="http://schemas.xmlsoap.org/soap/envelope/">
          <soap:Body><getPersona_v2Response><personaReturn>
            <datosGenerales><idPersona>{cuit ?? Cuit}</idPersona><estadoClave>ACTIVO</estadoClave>
              <apellido>GARCIA</apellido><nombre>ANA</nombre>
              <domicilioFiscal><direccion>SAN MANUEL 9</direccion><localidad>SAN MANUEL</localidad>
                <descripcionProvincia>BUENOS AIRES</descripcionProvincia></domicilioFiscal>
            </datosGenerales>{tax}</personaReturn></getPersona_v2Response></soap:Body>
        </soap:Envelope>
        """;

    private sealed class Handler(string response) : HttpMessageHandler
    {
        public string Url { get; private set; } = "";
        public string Body { get; private set; } = "";

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Url = request.RequestUri!.ToString();
            Body = await request.Content!.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(response, Encoding.UTF8, "text/xml")
            };
        }
    }
}
