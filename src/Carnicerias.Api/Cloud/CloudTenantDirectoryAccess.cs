using System.Data.Common;
using Carnicerias.Infrastructure;
using Carnicerias.PlatformAccess;
using Microsoft.EntityFrameworkCore;

namespace Carnicerias.Api.Cloud;

public sealed record CloudTenantDirectoryCheck(TenantDirectoryEntry? Entry, bool IsAvailable);

public sealed class CloudTenantDirectoryAccess(TenantDirectoryStore directory, PlatformAccessDbContext db,
    ILogger<CloudTenantDirectoryAccess> logger)
{
    private static readonly Action<ILogger, Guid, Exception?> LogUnavailable = LoggerMessage.Define<Guid>(
        LogLevel.Warning, new EventId(4101, "TenantDirectoryUnavailable"),
        "Tenant directory unavailable for {TenantId}");

    public async Task<CloudTenantDirectoryCheck> CheckAsync(CloudTenantSettings settings,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var snapshot = await directory.ReadLocalSnapshotAsync(settings.TenantId, cancellationToken);
            var entry = snapshot?.Entry;
            if (entry is null || entry.Registration.CompanyId != settings.CompanyId || entry.Registration.Code != settings.Code)
            {
                LogUnavailable(logger, settings.TenantId, null);
                return new(null, false);
            }
            var available = TenantDirectoryBinding.MatchesInstallation(snapshot, settings.TenantId,
                settings.CompanyId, settings.Code, settings.ConnectionSecretReference,
                settings.DataProtectionKeyReference, db.Database.GetMigrations().LastOrDefault()) &&
                (settings.DirectoryRegistration is null ||
                 TenantDirectoryBinding.MatchesRegistration(entry.Registration, settings.DirectoryRegistration));
            if (!available) LogUnavailable(logger, settings.TenantId, null);
            return new(entry, available);
        }
        catch (Exception exception) when (exception is DbException or ArgumentException or InvalidDataException)
        {
            LogUnavailable(logger, settings.TenantId, exception);
            return new(null, false);
        }
    }

    public async Task<TenantDirectoryEntry?> FindReadyAsync(CloudTenantSettings settings,
        CancellationToken cancellationToken = default)
    {
        var check = await CheckAsync(settings, cancellationToken);
        return check.IsAvailable ? check.Entry : null;
    }
}
