using Apps.Sitecore.Api;
using Apps.Sitecore.Invocables;
using Apps.Sitecore.Models.Entities;
using Apps.Sitecore.Polling.Memory;
using Apps.Sitecore.Polling.Requests;
using Apps.SitecoreXmCloud.Models.Entities;
using Apps.SitecoreXmCloud.Polling.Response;
using Blackbird.Applications.SDK.Blueprints;
using Blackbird.Applications.Sdk.Common;
using Blackbird.Applications.Sdk.Common.Invocation;
using Blackbird.Applications.Sdk.Common.Polling;
using RestSharp;
using System.Globalization;

namespace Apps.Sitecore.Polling;

[PollingEventList("Content")]
public class ContentPollingList(InvocationContext invocationContext) : SitecoreInvocable(invocationContext)
{
    [PollingEvent("On content created", "Polls for items that have been created since the last poll."), MultipleEvents]
    public Task<PollingEventResponse<DateMemory, List<ItemEntity>>> OnItemsCreated(
        PollingEventRequest<DateMemory> request,
        [PollingEventParameter] PollingItemRequest input)
    {
        var endpoint = $"/Search?locale={input.Locale}&rootPath={input.RootPath}";
        if (request.Memory is not null)
        {
            var createdAt = request.Memory.LastInteractionDate.ToString("o", CultureInfo.InvariantCulture);
            endpoint += $"&createdOperation=GreaterOrEqual&createdAt={Uri.EscapeDataString(createdAt)}";
        }

        return HandleItemsPolling<ItemEntity>(request, endpoint, item => item.CreatedAt, true);
    }

    [PollingEvent("On content updated", "Polls for items that have been updated since the last poll."), MultipleEvents]
    [BlueprintEventDefinition(BlueprintEvent.ContentCreatedOrUpdated)]
    public Task<PollingEventResponse<DateMemory, List<PollingItemEntity>>> OnItemsUpdated(
        PollingEventRequest<DateMemory> request,
        [PollingEventParameter] PollingItemRequest input)
    {
        var endpoint = $"/Search?locale={input.Locale}&rootPath={input.RootPath}";
        return HandleItemsPolling<PollingItemEntity>(request, endpoint, item => item.UpdatedAt, true);
    }

    [PollingEvent("On content assigned to workflow state", "Polls for items that currently have a specific workflow state"), MultipleEvents]
    public Task<PollingEventResponse<DateMemory, List<PollingItemEntity>>> OnItemsWithWorkflowState(
        PollingEventRequest<DateMemory> request,
        [PollingEventParameter] PollingItemRequest input,
        [PollingEventParameter] WorkflowStateRequest workflowStateRequest)
    {
        var endpoint = $"/Search?locale={input.Locale}&rootPath={input.RootPath}&currentStateId={workflowStateRequest.WorkflowStateId}";
        return HandleItemsPolling<PollingItemEntity>(request, endpoint, item => item.UpdatedAt, false);
    }

    private async Task<PollingEventResponse<DateMemory, List<T>>> HandleItemsPolling<T>(
        PollingEventRequest<DateMemory> request,
        string endpoint,
        Func<T, DateTime> getItemDate,
        bool onlyItemsAfterLastPoll) where T : BaseItemEntity
    {
        var items = (await Client.Paginate<T>(new SitecoreRequest(endpoint, Method.Get, Creds))).ToList();

        return SelectItemsToFly(request.Memory, items, getItemDate, onlyItemsAfterLastPoll, DateTime.UtcNow);
    }

    public static PollingEventResponse<DateMemory, List<T>> SelectItemsToFly<T>(
        DateMemory? memory,
        List<T> items,
        Func<T, DateTime> getItemDate,
        bool onlyItemsAfterLastPoll,
        DateTime nowUtc) where T : BaseItemEntity
    {
        if (items.Count == 0)
            return NoFlight<T>(memory ?? new DateMemory { LastInteractionDate = nowUtc });

        if (memory == null)
            return NoFlight<T>(new DateMemory { LastInteractionDate = items.Max(getItemDate) });

        var itemsToFly = onlyItemsAfterLastPoll
            ? items.Where(item => getItemDate(item) > memory.LastInteractionDate).ToList()
            : items;

        if (itemsToFly.Count == 0)
            return NoFlight<T>(memory);

        memory.LastInteractionDate = itemsToFly.Max(getItemDate);

        return new PollingEventResponse<DateMemory, List<T>>
        {
            FlyBird = true,
            Memory = memory,
            Result = itemsToFly
        };
    }

    private static PollingEventResponse<DateMemory, List<T>> NoFlight<T>(DateMemory memory)
        => new()
        {
            FlyBird = false,
            Memory = memory,
            Result = null
        };
}
