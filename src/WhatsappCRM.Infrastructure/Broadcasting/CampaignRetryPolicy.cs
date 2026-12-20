using WhatsappCRM.Modules.Broadcasting.Campaigns;

namespace WhatsappCRM.Infrastructure.Broadcasting;

public static class CampaignRetryPolicy
{
    public const int MaxRetries = 3;

    // Only explicitly recognised temporary Meta errors are retried.
    public static bool IsTemporary(string? code) => code is "131049" or "2" or "130429" or "131016";

    public static void RecordFailure(CampaignRecipient recipient, DateTimeOffset observedAt)
    {
        recipient.NextRetryAt = null;
        if (!recipient.AutoRetryEnabled) return;
        if (!IsTemporary(recipient.ErrorCode))
        {
            recipient.RetryState = "NotRetryable";
            recipient.RetryStopReason = "This error requires review before sending again.";
        }
        else if (recipient.RetryCount >= MaxRetries)
        {
            recipient.RetryState = "Exhausted";
            recipient.RetryStopReason = "The maximum of three retries has been reached.";
        }
        else
        {
            recipient.RetryState = "Scheduled";
            recipient.RetryStopReason = null;
            recipient.NextRetryAt = observedAt.AddHours(24);
        }
    }
}
