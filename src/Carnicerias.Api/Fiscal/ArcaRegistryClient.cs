using System.Text;
using System.Text.Json;
using System.Xml;
using System.Xml.Linq;

namespace Carnicerias.Api.Fiscal;

public sealed record ArcaRegistryPerson(string Cuit, string? Name, string? Address,
    string? Locality, string? Province, string? TaxStatus, string? PostalCode=null,
    string? DocumentType=null,string? RegistryDataJson=null);

public enum ArcaRegistryUnavailability
{
    NotFound,
    ConstanciaUnavailable,
    MissingGeneral,
    CuitMismatch,
    Inactive
}

public sealed record ArcaRegistryLookupResult(ArcaRegistryPerson? Person,
    ArcaRegistryUnavailability? Unavailability, string? Detail = null);

/// <summary>Read-only CUIT lookup with explicit, separate homologation and production entry points.</summary>
public sealed class ArcaRegistryClient(HttpClient httpClient)
{
    private const string Endpoint = "https://awshomo.arca.gob.ar/sr-padron/webservices/personaServiceA5";
    private static readonly XNamespace Soap = "http://schemas.xmlsoap.org/soap/envelope/";
    private static readonly XNamespace Registry = "http://a5.soap.ws.server.puc.sr/";

    public async Task<ArcaRegistryPerson?> GetPersonAsync(ArcaAccessTicket ticket,
        string cuit, CancellationToken cancellationToken = default) =>
        (await LookupAsync(ticket, cuit, cancellationToken)).Person;

    public Task<ArcaRegistryLookupResult> LookupAsync(ArcaAccessTicket ticket,
        string cuit,CancellationToken cancellationToken=default)
        =>LookupCoreAsync(ticket,cuit,Endpoint,false,cancellationToken);

    public Task<ArcaRegistryLookupResult> LookupProductionAsync(ArcaAccessTicket ticket,
        string cuit,CancellationToken cancellationToken=default)
        =>LookupCoreAsync(ticket,cuit,"https://aws.arca.gob.ar/sr-padron/webservices/personaServiceA5",true,cancellationToken);

    private async Task<ArcaRegistryLookupResult> LookupCoreAsync(ArcaAccessTicket ticket,
        string cuit,string endpoint,bool production,CancellationToken cancellationToken)
    {
        var environmentName=production?"producción":"homologación";
        ArgumentNullException.ThrowIfNull(ticket);
        if (string.IsNullOrWhiteSpace(ticket.Token) || string.IsNullOrWhiteSpace(ticket.Sign) ||
            !ValidCuit(ticket.Cuit) || !ValidCuit(cuit))
            throw new ArgumentException("A valid registry ticket and CUIT are required.");

        var envelope = new XDocument(new XElement(Soap + "Envelope",
            new XElement(Soap + "Body", new XElement(Registry + "getPersona_v2",
                new XElement("token", ticket.Token), new XElement("sign", ticket.Sign),
                new XElement("cuitRepresentada", ticket.Cuit), new XElement("idPersona", cuit)))));
        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint)
        {
            Content = new StringContent(envelope.ToString(SaveOptions.DisableFormatting),
                Encoding.UTF8, "text/xml")
        };
        using var response = await httpClient.SendAsync(request,
            HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        await response.Content.LoadIntoBufferAsync(1_000_000, cancellationToken);
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var reader = XmlReader.Create(stream, new XmlReaderSettings
        {
            Async = true, DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null,
            MaxCharactersInDocument = 1_000_000
        });
        var document = await XDocument.LoadAsync(reader, LoadOptions.None, cancellationToken);
        if (document.Descendants().Any(item => item.Name.LocalName == "Fault"))
            throw new InvalidDataException("ARCA registry returned a SOAP fault.");
        response.EnsureSuccessStatusCode();
        var body = document.Root?.Elements().SingleOrDefault(item => item.Name.LocalName == "Body");
        var result = body?.Elements().SingleOrDefault(item => item.Name.LocalName == "getPersona_v2Response")
            ?.Elements().SingleOrDefault(item => item.Name.LocalName == "personaReturn")
            ?? throw new InvalidDataException("ARCA registry response is incomplete.");
        if (Child(result, "errorConstancia") is { } constanciaError)
        {
            var detail = constanciaError.Elements().FirstOrDefault(item =>
                item.Name.LocalName == "error")?.Value.Trim();
            var safeDetail = detail is { Length: > 0 and <= 200 } &&
                detail.All(character => !char.IsControl(character)) ? detail : null;
            var notFound = string.Equals(detail, "No existe persona con ese Id",
                StringComparison.OrdinalIgnoreCase);
            return new(null, notFound ? ArcaRegistryUnavailability.NotFound :
                ArcaRegistryUnavailability.ConstanciaUnavailable, safeDetail);
        }
        var general = Child(result, "datosGenerales");
        if (general is null) return new(null, ArcaRegistryUnavailability.MissingGeneral);
        if (Read(general, "idPersona") != cuit)
            return new(null, ArcaRegistryUnavailability.CuitMismatch);
        if (Read(general, "estadoClave") != "ACTIVO")
            return new(null, ArcaRegistryUnavailability.Inactive);

        var address = Child(general, "domicilioFiscal");
        var name = Read(general, "razonSocial") ??
            Join(Read(general, "apellido"), Read(general, "nombre"));
        var registered = HasActiveTax(Child(result, "datosRegimenGeneral"), "30");
        var exempt = HasActiveTax(Child(result, "datosRegimenGeneral"), "32");
        var smallTaxpayer = HasActiveTax(Child(result, "datosMonotributo"), "20");
        var generalError = Child(result, "errorRegimenGeneral") is not null;
        var smallTaxpayerError = Child(result, "errorMonotributo") is not null;
        var status = registered && !exempt && !smallTaxpayer &&
            !generalError ? "registered" :
            exempt && !registered && !smallTaxpayer &&
            !generalError ? "exempt" :
            smallTaxpayer && !registered && !exempt &&
            !smallTaxpayerError ? "smallTaxpayer" : null;
        var statusNotice = status is not null ? null :
            (registered ? 1 : 0) + (exempt ? 1 : 0) + (smallTaxpayer ? 1 : 0) > 1
                ? $"ARCA {environmentName} informó más de una condición fiscal activa; verificá la ficha antes de emitir."
                : generalError || smallTaxpayerError
                    ? $"ARCA {environmentName} no devolvió una condición fiscal verificable y comunicó un error de régimen; verificá la ficha antes de emitir."
                    : $"ARCA {environmentName} no informó IVA, IVA exento ni monotributo activos para este CUIT; verificá la ficha antes de emitir.";
        return new(new ArcaRegistryPerson(cuit, Bounded(name, 200),
            Bounded(Read(address, "direccion"), 200),
            Bounded(Read(address, "localidad"), 100),
            Bounded(Read(address, "descripcionProvincia"), 100), status,
            Bounded(Read(address,"codPostal"),16),Bounded(Read(general,"tipoClave"),8),
            RegistrySnapshot(result,production)), null, statusNotice);
    }

    private static string RegistrySnapshot(XElement result,bool production)
    {
        var data=result.Elements().Where(e=>e.Name.LocalName is "datosGenerales" or "datosRegimenGeneral" or "datosMonotributo" or "errorRegimenGeneral" or "errorMonotributo")
            .GroupBy(e=>e.Name.LocalName).ToDictionary(g=>g.Key,g=>ToRegistryValue(g.First()));
        data["environment"]=production?"production":"homologation";return JsonSerializer.Serialize(data);
    }

    private static object ToRegistryValue(XElement element,int depth=0)
    {
        if(depth>16)throw new InvalidDataException("Registry nesting too deep.");
        if(!element.HasElements)return element.Value.Trim();
        return element.Elements().GroupBy(e=>e.Name.LocalName).ToDictionary(g=>g.Key,
            g=>g.Count()==1?ToRegistryValue(g.First(),depth+1):(object)g.Select(e=>ToRegistryValue(e,depth+1)).ToArray());
    }

    private static bool HasActiveTax(XElement? group, string id) =>
        group?.Elements().Any(item => item.Name.LocalName == "impuesto" &&
            Read(item, "idImpuesto") == id && Read(item, "estadoImpuesto") == "AC") == true;

    private static XElement? Child(XElement? parent, string name) =>
        parent?.Elements().SingleOrDefault(item => item.Name.LocalName == name);

    private static string? Read(XElement? parent, string name) =>
        Child(parent, name)?.Value.Trim() is { Length: > 0 } value ? value : null;

    private static string? Join(string? first, string? second) =>
        string.Join(' ', new[] { first, second }.Where(item => !string.IsNullOrWhiteSpace(item)));

    private static string? Bounded(string? value, int maximum) =>
        value is { Length: > 0 } && value.Length <= maximum ? value : null;

    private static bool ValidCuit(string value) => value.Length == 11 && value.All(char.IsAsciiDigit);
}
