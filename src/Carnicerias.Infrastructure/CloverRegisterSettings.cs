namespace Carnicerias.Infrastructure;

/// <summary>Sandbox terminal binding, scoped to the exact app and merchant verified when assigned.</summary>
public sealed class CloverRegisterSettings
{
    private CloverRegisterSettings() { }
    public CloverRegisterSettings(Guid companyId, Guid branchId, Guid posTerminalId,
        string clientId, string merchantId, string remoteApplicationId, string deviceId,
        Guid actorId, DateTimeOffset now)
    {
        if (companyId == Guid.Empty || branchId == Guid.Empty || posTerminalId == Guid.Empty)
            throw new ArgumentException("Company, branch and register are required.");
        CompanyId = companyId; BranchId = branchId; PosTerminalId = posTerminalId;
        Update(clientId, merchantId, remoteApplicationId, deviceId, actorId, now);
    }
    public Guid CompanyId { get; private set; }
    public Guid BranchId { get; private set; }
    public Guid PosTerminalId { get; private set; }
    public string ClientId { get; private set; } = string.Empty;
    public string MerchantId { get; private set; } = string.Empty;
    public string RemoteApplicationId { get; private set; } = string.Empty;
    public string DeviceId { get; private set; } = string.Empty;
    public Guid UpdatedByUserId { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }
    public static bool ValidBinding(string? clientId, string? merchantId, string? raid, string? deviceId) =>
        Identifier(clientId, 13) && Identifier(merchantId, 13) && raid is { Length: 27 } &&
        raid[13] == '.' && Identifier(raid[..13], 13) && raid[14..] == clientId &&
        deviceId is { Length: > 0 and <= 100 } && deviceId.All(c => char.IsAsciiLetterOrDigit(c) || c is '_' or '-');
    private static bool Identifier(string? value, int length) => value?.Length == length &&
        value.All(c => char.IsAsciiDigit(c) || c is >= 'A' and <= 'Z');
    public void Update(string clientId, string merchantId, string raid, string deviceId, Guid actorId, DateTimeOffset now)
    {
        if (!ValidBinding(clientId, merchantId, raid, deviceId) || actorId == Guid.Empty)
            throw new ArgumentException("Invalid Clover device binding.");
        ClientId = clientId; MerchantId = merchantId; RemoteApplicationId = raid; DeviceId = deviceId;
        UpdatedByUserId = actorId; UpdatedAtUtc = now.ToUniversalTime();
    }
    public bool Matches(CloverGatewaySettings? gateway) => gateway is not null &&
        gateway.CompanyId == CompanyId && gateway.ClientId == ClientId && gateway.MerchantId == MerchantId;
}
