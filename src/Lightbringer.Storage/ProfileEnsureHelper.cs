using Lightbringer.Core.Entities;
using Lightbringer.Core.Services;
using Microsoft.EntityFrameworkCore;

namespace Lightbringer.Storage;

internal static class ProfileEnsureHelper
{
    public static async Task EnsureProfileExistsAsync(
        LightbringerDbContext db,
        IBrowserPaths paths,
        string profileId,
        CancellationToken ct)
    {
        if (await db.Profiles.AnyAsync(p => p.Id == profileId, ct).ConfigureAwait(false))
        {
            return;
        }

        var now = DateTimeOffset.UtcNow.ToString("O");
        db.Profiles.Add(new ProfileEntity
        {
            Id = profileId,
            Name = profileId == "default" ? "Default" : profileId,
            DataFolder = paths.GetProfileUserDataFolder(profileId),
            IsDefault = profileId == "default",
            CreatedUtc = now,
            UpdatedUtc = now
        });
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
    }
}
