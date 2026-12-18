using Lightbringer.Core.Entities;

namespace Lightbringer.Core.Services;

public interface IProfileService
{
    Task<ProfileEntity> EnsureDefaultProfileAsync(CancellationToken ct = default);
    Task<IReadOnlyList<ProfileEntity>> GetProfilesAsync(CancellationToken ct = default);
    Task<ProfileEntity?> GetProfileAsync(string profileId, CancellationToken ct = default);
    Task<ProfileEntity> CreateProfileAsync(string name, string icon = "globe", string accentColor = "#0f2b4c", CancellationToken ct = default);
    Task UpdateProfileAsync(string profileId, string name, string icon, string accentColor, CancellationToken ct = default);
    Task SetDefaultProfileAsync(string profileId, CancellationToken ct = default);
    Task DeleteProfileAsync(string profileId, bool deleteDiskData = false, CancellationToken ct = default);
    void EnsureProfileFolderHealthy(ProfileEntity profile);
}
