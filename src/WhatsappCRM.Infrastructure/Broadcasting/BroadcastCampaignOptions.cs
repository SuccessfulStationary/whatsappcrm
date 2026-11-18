using WhatsappCRM.Modules.Tenants;

namespace WhatsappCRM.Infrastructure.Broadcasting;

public sealed class BroadcastCampaignOptions
{
    public const string SectionName = "BroadcastCampaigns";

    public int BatchSize { get; set; } = 50;

    public int DefaultDelayBetweenBatchesSeconds { get; set; } = 5;

    public Dictionary<string, int> DelayBetweenBatchesSecondsByMessagingTier { get; set; } = new(StringComparer.OrdinalIgnoreCase)
    {
        [MessagingTier.Unknown.ToString()] = 60,
        [MessagingTier.Tier250.ToString()] = 60,
        [MessagingTier.Tier1000.ToString()] = 30,
        [MessagingTier.Tier2000.ToString()] = 30,
        [MessagingTier.Tier10000.ToString()] = 10,
        [MessagingTier.Tier100000.ToString()] = 2,
        [MessagingTier.Unlimited.ToString()] = 0
    };

    public int GetBatchSize() => Math.Max(1, BatchSize);

    public TimeSpan GetDelayBetweenBatches(MessagingTier messagingTier)
    {
        var delaySeconds = DelayBetweenBatchesSecondsByMessagingTier.TryGetValue(messagingTier.ToString(), out var tierDelaySeconds)
            ? tierDelaySeconds
            : DefaultDelayBetweenBatchesSeconds;

        return TimeSpan.FromSeconds(Math.Max(0, delaySeconds));
    }
}
