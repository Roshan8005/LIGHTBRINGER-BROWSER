using Lightbringer.Application.Tabs;
using Xunit;

namespace Lightbringer.UnitTests;

public sealed class TabManagerTests
{
    [Fact]
    public void CloseTab_SelectsRightNeighbor_OrLeftWhenLast()
    {
        var manager = new TabManager();
        var t1 = manager.CreateTab(new Uri("https://one.example/"), "One");
        var t2 = manager.CreateTab(new Uri("https://two.example/"), "Two");
        var t3 = manager.CreateTab(new Uri("https://three.example/"), "Three");

        manager.SelectTab(t2.Id);
        var closeMiddle = manager.CloseTab(t2.Id);
        Assert.NotNull(closeMiddle);
        Assert.Equal(t3.Id, closeMiddle!.NextActiveTab?.Id);

        var closeLast = manager.CloseTab(t3.Id);
        Assert.NotNull(closeLast);
        Assert.Equal(t1.Id, closeLast!.NextActiveTab?.Id);
    }

    [Fact]
    public void ReopenClosedTab_UsesLifoOrder()
    {
        var manager = new TabManager();
        var t1 = manager.CreateTab(new Uri("https://first.example/"), "First");
        var t2 = manager.CreateTab(new Uri("https://second.example/"), "Second");

        manager.CloseTab(t1.Id);
        manager.CloseTab(t2.Id);

        var reopened1 = manager.ReopenClosedTab();
        var reopened2 = manager.ReopenClosedTab();

        Assert.Equal("https://second.example/", reopened1?.Uri?.AbsoluteUri);
        Assert.Equal("https://first.example/", reopened2?.Uri?.AbsoluteUri);
        Assert.Null(manager.ReopenClosedTab());
    }

    [Fact]
    public void TogglePin_AndMoveTab_EnforcePartitionBounds()
    {
        var manager = new TabManager();
        var t1 = manager.CreateTab(new Uri("https://a.example/"), "A");
        var t2 = manager.CreateTab(new Uri("https://b.example/"), "B");
        var t3 = manager.CreateTab(new Uri("https://c.example/"), "C");

        Assert.True(manager.TogglePin(t3.Id));
        Assert.Equal(t3.Id, manager.Tabs[0].Id);
        Assert.True(manager.Tabs[0].IsPinned);

        // Pinned tab cannot move into unpinned section (clamped to index 0)
        Assert.False(manager.MoveTab(0, 2));
        // Unpinned tab cannot move into pinned section (clamped to index 1)
        Assert.True(manager.MoveTab(2, 0));
        Assert.Equal(t2.Id, manager.Tabs[1].Id);
    }

    [Fact]
    public void SelectNextAndPrevious_WrapAround()
    {
        var manager = new TabManager();
        var t1 = manager.CreateTab(title: "One");
        var t2 = manager.CreateTab(title: "Two");

        Assert.Equal(t2.Id, manager.ActiveTab?.Id);
        Assert.Equal(t1.Id, manager.SelectNextTab()?.Id);
        Assert.Equal(t2.Id, manager.SelectPreviousTab()?.Id);
    }

    [Fact]
    public void DuplicateTab_InsertsAfterSourceAndActivates()
    {
        var manager = new TabManager();
        var t1 = manager.CreateTab(new Uri("https://dup.example/"), "Dup");
        var t2 = manager.CreateTab(new Uri("https://other.example/"), "Other");

        var dup = manager.DuplicateTab(t1.Id);
        Assert.NotNull(dup);
        Assert.Equal(3, manager.Tabs.Count);
        Assert.Equal(dup!.Id, manager.Tabs[1].Id);
        Assert.Equal(dup.Id, manager.ActiveTab?.Id);
        Assert.Equal("https://dup.example/", dup.Uri?.AbsoluteUri);
    }
}
