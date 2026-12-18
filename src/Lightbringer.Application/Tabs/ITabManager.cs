namespace Lightbringer.Application.Tabs;

public sealed class BrowserTabModel
{
    public BrowserTabModel(string id, Uri? uri = null, string title = "New Tab", bool isPinned = false)
    {
        Id = id;
        Uri = uri;
        Title = title;
        IsPinned = isPinned;
    }

    public string Id { get; }
    public Uri? Uri { get; set; }
    public string Title { get; set; }
    public bool IsPinned { get; set; }
    public bool IsMuted { get; set; }
    public string WorkspaceId { get; set; } = "default-ws";
    public string? TabGroupId { get; set; }
}

public sealed record ClosedTabRecord(Uri? Uri, string Title, bool IsPinned);

public sealed record TabCloseResult(BrowserTabModel ClosedTab, BrowserTabModel? NextActiveTab);

public interface ITabManager
{
    IReadOnlyList<BrowserTabModel> Tabs { get; }
    BrowserTabModel? ActiveTab { get; }
    int ClosedTabCount { get; }

    BrowserTabModel CreateTab(Uri? initialUri = null, string title = "New Tab", bool isPinned = false, bool activate = true);
    BrowserTabModel? DuplicateTab(string tabId);
    TabCloseResult? CloseTab(string tabId);
    BrowserTabModel? ReopenClosedTab();
    bool SelectTab(string tabId);
    BrowserTabModel? SelectNextTab();
    BrowserTabModel? SelectPreviousTab();
    bool TogglePin(string tabId);
    bool MoveTab(int oldIndex, int newIndex);
}
