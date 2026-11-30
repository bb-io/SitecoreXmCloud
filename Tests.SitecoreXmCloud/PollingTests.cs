using Apps.Sitecore.Polling;
using Apps.Sitecore.Polling.Memory;
using Blackbird.Applications.Sdk.Common.Polling;
using Tests.Sitecore.Base;

namespace Tests.Sitecore;

[TestClass]
public class PollingTests : TestBase
{
    private static readonly PollingItemRequest HomeInput = new()
    {
        Locale = "en",
        RootPath = "/sitecore/content/home"
    };

    [TestMethod]
    public async Task OnItemsCreated_IsSuccess()
    {
        var polling = new ContentPollingList(InvocationContext);
        var request = new PollingEventRequest<DateMemory>
        {
            Memory = new DateMemory { LastInteractionDate = DateTime.UtcNow.AddHours(-1) }
        };

        var result = await polling.OnItemsCreated(request, HomeInput);

        foreach (var item in result.Result ?? [])
        {
            Console.WriteLine($"ID: {item.Id}, Name: {item.Name}, Language: {item.Language}, FullPath: {item.FullPath}, CreatedAt: {item.CreatedAt}");
        }
        Assert.AreEqual(result.FlyBird, result.Result is not null);
    }

    [TestMethod]
    public async Task OnItemsUpdated_IsSuccess()
    {
        var polling = new ContentPollingList(InvocationContext);
        var request = new PollingEventRequest<DateMemory>
        {
            Memory = new DateMemory { LastInteractionDate = DateTime.Parse("2025-01-01T15:30:08.0000000Z") }
        };

        var result = await polling.OnItemsUpdated(request, HomeInput);

        foreach (var item in result.Result ?? [])
        {
            Console.WriteLine($"ID: {item.ContentId}, Name: {item.Name}, Language: {item.Language}, FullPath: {item.FullPath}, UpdatedAt: {item.UpdatedAt}");
        }
        Assert.AreEqual(result.FlyBird, result.Result is not null);
    }
}
