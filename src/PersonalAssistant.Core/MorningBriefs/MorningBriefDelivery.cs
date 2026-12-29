using PersonalAssistant.Core.Conversations;
using PersonalAssistant.Core.Messaging;

namespace PersonalAssistant.Core.MorningBriefs;

/// <summary>Serializes scheduled and reply-triggered delivery within the single application replica.</summary>
public sealed class MorningBriefDeliveryGate
{
    internal SemaphoreSlim Semaphore { get; } = new(1, 1);
}

public sealed class MorningBriefDelivery(
    IMorningBriefStore briefs, IMessageSender sender, IConversationStore conversations,
    MorningBriefDeliveryGate gate)
{
    /// <summary>
    /// Delivers what is waiting for a reply. Once today's evening brief exists, a morning brief
    /// that was never opened is out of date and is not sent any more.
    /// </summary>
    public async Task<bool> TryDeliverLatestAsync(string phoneNumber, DateOnly date, CancellationToken cancellationToken = default)
    {
        var evening = await briefs.GetAsync(phoneNumber, date, BriefKind.Evening, cancellationToken);

        return await TryDeliverAsync(
            phoneNumber, date, evening is null ? BriefKind.Morning : BriefKind.Evening, cancellationToken);
    }

    public async Task<bool> TryDeliverAsync(
        string phoneNumber, DateOnly date, BriefKind kind = BriefKind.Morning, CancellationToken cancellationToken = default)
    {
        await gate.Semaphore.WaitAsync(cancellationToken);
        try
        {
            var brief = await briefs.GetAsync(phoneNumber, date, kind, cancellationToken);
            if (brief is null || brief.IsDelivered) return false;
            await sender.SendTextAsync(phoneNumber, brief.Content, cancellationToken);
            await briefs.TryMarkDeliveredAsync(phoneNumber, date, kind, cancellationToken);
            await conversations.AddAssistantReplyAsync(phoneNumber, brief.Content, cancellationToken);
            return true;
        }
        finally { gate.Semaphore.Release(); }
    }
}
