using Apps.Sitecore.Models.Entities;
using Apps.Sitecore.Polling;
using Apps.Sitecore.Polling.Memory;
using Apps.SitecoreXmCloud.Polling.Response;

namespace Tests.Sitecore;

[TestClass]
public class PollingItemSelectionTests
{
    private static readonly DateTime LastPoll = new(2026, 1, 10, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime NowUtc = new(2026, 1, 10, 13, 0, 0, DateTimeKind.Utc);

    private static PollingItemEntity UpdatedItem(string id, DateTime updatedAt)
        => new() { ContentId = id, UpdatedAt = updatedAt };

    [TestMethod]
    public void SelectItemsToFly_ItemsChangedAfterLastPoll_ReturnsEachChangedItemSeparately()
    {
        var items = new List<PollingItemEntity>
        {
            UpdatedItem("item-old", LastPoll.AddMinutes(-5)),
            UpdatedItem("item-1", LastPoll.AddMinutes(10)),
            UpdatedItem("item-2", LastPoll.AddMinutes(20))
        };

        var response = ContentPollingList.SelectItemsToFly(new DateMemory { LastInteractionDate = LastPoll }, items, x => x.UpdatedAt, true, NowUtc);

        Assert.IsTrue(response.FlyBird);
        CollectionAssert.AreEqual(new[] { "item-1", "item-2" }, response.Result!.Select(x => x.ContentId).ToArray());
        Assert.AreEqual(LastPoll.AddMinutes(20), response.Memory.LastInteractionDate);
    }

    [TestMethod]
    public void SelectItemsToFly_CreatedItemReturnedAgainAtSameTimestamp_DoesNotFly()
    {
        var items = new List<ItemEntity> { new() { Id = "item-1", CreatedAt = LastPoll } };

        var response = ContentPollingList.SelectItemsToFly(new DateMemory { LastInteractionDate = LastPoll }, items, x => x.CreatedAt, true, NowUtc);

        Assert.IsFalse(response.FlyBird);
        Assert.IsNull(response.Result);
        Assert.AreEqual(LastPoll, response.Memory.LastInteractionDate);
    }

    [TestMethod]
    public void SelectItemsToFly_FirstRun_DoesNotFlyAndRemembersLatestItemDate()
    {
        var items = new List<PollingItemEntity>
        {
            UpdatedItem("item-1", LastPoll),
            UpdatedItem("item-2", LastPoll.AddMinutes(30))
        };

        var response = ContentPollingList.SelectItemsToFly(null, items, x => x.UpdatedAt, true, NowUtc);

        Assert.IsFalse(response.FlyBird);
        Assert.IsNull(response.Result);
        Assert.AreEqual(LastPoll.AddMinutes(30), response.Memory.LastInteractionDate);
    }

    [TestMethod]
    public void SelectItemsToFly_FirstRunWithoutItems_RemembersCurrentTime()
    {
        var response = ContentPollingList.SelectItemsToFly(null, new List<PollingItemEntity>(), x => x.UpdatedAt, true, NowUtc);

        Assert.IsFalse(response.FlyBird);
        Assert.IsNull(response.Result);
        Assert.AreEqual(NowUtc, response.Memory.LastInteractionDate);
    }

    [TestMethod]
    public void SelectItemsToFly_WorkflowStateWithoutDateFilter_ReturnsAllItemsInState()
    {
        var items = new List<PollingItemEntity>
        {
            UpdatedItem("item-old", LastPoll.AddMinutes(-5)),
            UpdatedItem("item-1", LastPoll.AddMinutes(10))
        };

        var response = ContentPollingList.SelectItemsToFly(new DateMemory { LastInteractionDate = LastPoll }, items, x => x.UpdatedAt, false, NowUtc);

        Assert.IsTrue(response.FlyBird);
        Assert.AreEqual(2, response.Result!.Count);
    }
}
