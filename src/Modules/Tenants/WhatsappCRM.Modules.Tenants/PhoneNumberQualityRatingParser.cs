namespace WhatsappCRM.Modules.Tenants;

public static class PhoneNumberQualityRatingParser
{
    public static PhoneNumberQualityRating ParseMetaValue(string? rawRating)
    {
        if (string.IsNullOrWhiteSpace(rawRating))
        {
            return PhoneNumberQualityRating.Unknown;
        }

        return rawRating.Trim().ToUpperInvariant() switch
        {
            "GREEN" => PhoneNumberQualityRating.Green,
            "YELLOW" => PhoneNumberQualityRating.Yellow,
            "RED" => PhoneNumberQualityRating.Red,
            "NA" or "N/A" or "NOT_AVAILABLE" => PhoneNumberQualityRating.NotAvailable,
            _ => PhoneNumberQualityRating.Unknown
        };
    }
}
