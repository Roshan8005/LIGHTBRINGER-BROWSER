using Velopack;
using Velopack.Sources;

namespace Lightbringer.Desktop.Services;

public interface IUpdateCheckService
{
    Task<string> CheckForUpdatesAsync(CancellationToken ct = default);
}

public sealed class UpdateCheckService : IUpdateCheckService
{
    private const string DefaultReleaseRepoUrl = "https://github.com/roshankumarsah/LIGHTBRINGER-BROWSER";

    public async Task<string> CheckForUpdatesAsync(CancellationToken ct = default)
    {
        try
        {
            var source = new GithubSource(DefaultReleaseRepoUrl, accessToken: null, prerelease: false);
            var mgr = new UpdateManager(source);
            if (!mgr.IsInstalled)
            {
                return "Portable/dev build (auto-update active when installed via Setup EXE).";
            }

            var updateInfo = await mgr.CheckForUpdatesAsync().ConfigureAwait(false);
            return updateInfo is null
                ? "You are running the latest version (v1.0.0)."
                : $"Update available: v{updateInfo.TargetFullRelease.Version}";
        }
        catch (Exception)
        {
            return "Unable to reach update feed (offline or no public release published yet).";
        }
    }
}
