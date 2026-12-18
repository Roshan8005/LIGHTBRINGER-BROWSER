using Lightbringer.Core.Engine;
using Lightbringer.Core.Entities;

namespace Lightbringer.Core.Services;

public interface IPermissionService
{
    Task<PermissionDecision?> GetDecisionAsync(string profileId, string origin, PermissionKind kind, CancellationToken ct = default);
    Task SetDecisionAsync(string profileId, string origin, PermissionKind kind, PermissionDecision decision, bool isPrivate, CancellationToken ct = default);
    Task<IReadOnlyList<PermissionEntity>> GetPermissionsAsync(string profileId, CancellationToken ct = default);
    Task DeletePermissionAsync(string permissionId, CancellationToken ct = default);
    Task ClearPermissionsAsync(string profileId, CancellationToken ct = default);
}

public sealed record ClearBrowsingDataOptions(
    bool ClearHistory,
    bool ClearDownloadsHistory,
    bool ClearSitePermissions,
    bool ClearSiteStorageAndCache);

public interface IClearBrowsingDataService
{
    Task ClearAsync(string profileId, ClearBrowsingDataOptions options, CancellationToken ct = default);
}
