namespace Lightbringer.Application.Tabs;

/// <summary>
/// Manages tab ordering, pinning partitions, neighbor selection, and LIFO reopen stack.
/// </summary>
public sealed class TabManager : ITabManager
{
    private const int MaxClosedHistory = 25;
    private readonly List<BrowserTabModel> _tabs = new();
    private readonly Stack<ClosedTabRecord> _closedStack = new();

    public IReadOnlyList<BrowserTabModel> Tabs => _tabs;
    public BrowserTabModel? ActiveTab { get; private set; }
    public int ClosedTabCount => _closedStack.Count;

    public BrowserTabModel CreateTab(Uri? initialUri = null, string title = "New Tab", bool isPinned = false, bool activate = true)
    {
        var tab = new BrowserTabModel(Guid.NewGuid().ToString("N"), initialUri, title, isPinned);
        if (isPinned)
        {
            var insertIndex = _tabs.FindLastIndex(t => t.IsPinned) + 1;
            _tabs.Insert(insertIndex, tab);
        }
        else
        {
            _tabs.Add(tab);
        }

        if (activate || ActiveTab is null)
        {
            ActiveTab = tab;
        }

        return tab;
    }

    public BrowserTabModel? DuplicateTab(string tabId)
    {
        var sourceIndex = _tabs.FindIndex(t => t.Id == tabId);
        if (sourceIndex < 0)
        {
            return null;
        }

        var source = _tabs[sourceIndex];
        var duplicate = new BrowserTabModel(Guid.NewGuid().ToString("N"), source.Uri, source.Title, source.IsPinned)
        {
            IsMuted = source.IsMuted
        };

        _tabs.Insert(sourceIndex + 1, duplicate);
        ActiveTab = duplicate;
        return duplicate;
    }

    public TabCloseResult? CloseTab(string tabId)
    {
        var index = _tabs.FindIndex(t => t.Id == tabId);
        if (index < 0)
        {
            return null;
        }

        var closing = _tabs[index];
        var wasActive = ActiveTab?.Id == closing.Id;

        _tabs.RemoveAt(index);

        if (_closedStack.Count >= MaxClosedHistory)
        {
            // Keep bounded history
            var items = _closedStack.ToArray();
            _closedStack.Clear();
            for (var i = Math.Min(items.Length - 1, MaxClosedHistory - 2); i >= 0; i--)
            {
                _closedStack.Push(items[i]);
            }
        }

        _closedStack.Push(new ClosedTabRecord(closing.Uri, closing.Title, closing.IsPinned));

        if (_tabs.Count == 0)
        {
            ActiveTab = null;
            return new TabCloseResult(closing, null);
        }

        if (wasActive)
        {
            // Smart neighbor selection: prefer right neighbor, otherwise left neighbor.
            var nextIndex = Math.Min(index, _tabs.Count - 1);
            ActiveTab = _tabs[nextIndex];
        }

        return new TabCloseResult(closing, ActiveTab);
    }

    public BrowserTabModel? ReopenClosedTab()
    {
        if (_closedStack.Count == 0)
        {
            return null;
        }

        var record = _closedStack.Pop();
        return CreateTab(record.Uri, record.Title, record.IsPinned, activate: true);
    }

    public bool SelectTab(string tabId)
    {
        var tab = _tabs.FirstOrDefault(t => t.Id == tabId);
        if (tab is null)
        {
            return false;
        }

        ActiveTab = tab;
        return true;
    }

    public BrowserTabModel? SelectNextTab()
    {
        if (_tabs.Count == 0)
        {
            return null;
        }

        var currentIndex = ActiveTab is null ? -1 : _tabs.FindIndex(t => t.Id == ActiveTab.Id);
        var nextIndex = (currentIndex + 1) % _tabs.Count;
        ActiveTab = _tabs[nextIndex];
        return ActiveTab;
    }

    public BrowserTabModel? SelectPreviousTab()
    {
        if (_tabs.Count == 0)
        {
            return null;
        }

        var currentIndex = ActiveTab is null ? 0 : _tabs.FindIndex(t => t.Id == ActiveTab.Id);
        var prevIndex = (currentIndex - 1 + _tabs.Count) % _tabs.Count;
        ActiveTab = _tabs[prevIndex];
        return ActiveTab;
    }

    public bool TogglePin(string tabId)
    {
        var currentIndex = _tabs.FindIndex(t => t.Id == tabId);
        if (currentIndex < 0)
        {
            return false;
        }

        var tab = _tabs[currentIndex];
        _tabs.RemoveAt(currentIndex);

        tab.IsPinned = !tab.IsPinned;
        if (tab.IsPinned)
        {
            var insertIndex = _tabs.FindLastIndex(t => t.IsPinned) + 1;
            _tabs.Insert(insertIndex, tab);
        }
        else
        {
            var firstUnpinned = _tabs.FindIndex(t => !t.IsPinned);
            if (firstUnpinned < 0)
            {
                _tabs.Add(tab);
            }
            else
            {
                _tabs.Insert(firstUnpinned, tab);
            }
        }

        return true;
    }

    public bool MoveTab(int oldIndex, int newIndex)
    {
        if (oldIndex < 0 || oldIndex >= _tabs.Count || newIndex < 0 || newIndex >= _tabs.Count || oldIndex == newIndex)
        {
            return false;
        }

        var tab = _tabs[oldIndex];
        var pinnedCount = _tabs.Count(t => t.IsPinned);

        // Enforce pinned/unpinned partition bounds.
        var clampedNewIndex = tab.IsPinned
            ? Math.Clamp(newIndex, 0, Math.Max(0, pinnedCount - 1))
            : Math.Clamp(newIndex, pinnedCount, _tabs.Count - 1);

        if (clampedNewIndex == oldIndex)
        {
            return false;
        }

        _tabs.RemoveAt(oldIndex);
        _tabs.Insert(clampedNewIndex, tab);
        return true;
    }
}
