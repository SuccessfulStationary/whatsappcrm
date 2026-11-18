namespace WhatsappCRM.Infrastructure.WhatsApp.PhoneNumbers;

public sealed class PhoneNumberHealthOptions
{
    public const string SectionName = "PhoneNumberHealth";

    public bool Enabled { get; set; } = true;

    public string CronExpression { get; set; } = "0 * * * *";

    public int StaleAfterMinutes { get; set; } = 360;

    public TimeSpan GetStaleAfter() => TimeSpan.FromMinutes(Math.Max(1, StaleAfterMinutes));
}
