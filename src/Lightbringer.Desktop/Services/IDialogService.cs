using Lightbringer.Core.Engine;
using Lightbringer.Core.Services;

namespace Lightbringer.Desktop.Services;

public sealed record PermissionPromptResult(PermissionDecision Decision, bool Remember);

public interface IDialogService
{
    bool ConfirmDangerousDownload(string fileName, Uri sourceUri);
    bool ConfirmDeleteProfile(string profileName);
    PermissionPromptResult PromptPermission(string origin, PermissionKind kind);
    ClearBrowsingDataOptions? PromptClearBrowsingData();
    string? ShowSaveHtmlDialog(string defaultFileName);
    string? ShowOpenHtmlDialog();
}
