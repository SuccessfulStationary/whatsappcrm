namespace WhatsappCRM.Modules.Tenants;

public static class MessagingTierCapabilities
{
    public static int GetRecipientLimit(MessagingTier messagingTier) =>
        messagingTier switch
        {
            MessagingTier.Tier250 => 250,
            MessagingTier.Tier1000 => 1000,
            MessagingTier.Tier2000 => 2000,
            MessagingTier.Tier10000 => 10000,
            MessagingTier.Tier100000 => 100000,
            MessagingTier.Unlimited => int.MaxValue,
            _ => 0
        };

    public static MessagingTier ParseMetaTier(string? rawTier)
    {
        if (string.IsNullOrWhiteSpace(rawTier))
        {
            return MessagingTier.Unknown;
        }

        var normalized = rawTier
            .Trim()
            .ToUpperInvariant()
            .Replace('-', '_')
            .Replace(" ", string.Empty)
            .Replace("TIER_", string.Empty)
            .Replace("TIER", string.Empty)
            .Replace("_", string.Empty);

        return normalized switch
        {
            "250" => MessagingTier.Tier250,
            "1K" or "1000" => MessagingTier.Tier1000,
            "2K" or "2000" => MessagingTier.Tier2000,
            "10K" or "10000" => MessagingTier.Tier10000,
            "100K" or "100000" => MessagingTier.Tier100000,
            "UNLIMITED" => MessagingTier.Unlimited,
            _ => MessagingTier.Unknown
        };
    }

    public static int? GetDashboardRecipientLimit(MessagingTier messagingTier) =>
        messagingTier == MessagingTier.Unlimited
            ? null
            : GetRecipientLimit(messagingTier);
}
