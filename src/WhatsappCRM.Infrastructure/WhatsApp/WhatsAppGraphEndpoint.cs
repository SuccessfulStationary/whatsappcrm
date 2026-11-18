namespace WhatsappCRM.Infrastructure.WhatsApp;

internal static class WhatsAppGraphEndpoint
{
    public static Uri BuildBaseAddress(string graphApiBaseUrl, string graphApiVersion)
    {
        var baseUrl = string.IsNullOrWhiteSpace(graphApiBaseUrl)
            ? "https://graph.facebook.com"
            : graphApiBaseUrl.Trim();

        var version = NormalizeGraphApiVersion(graphApiVersion);
        var baseAddress = $"{baseUrl.TrimEnd('/')}/v{version}/";

        if (!Uri.TryCreate(baseAddress, UriKind.Absolute, out var uri))
        {
            throw new InvalidOperationException($"WhatsApp Graph API base address '{baseAddress}' is not a valid absolute URI.");
        }

        return uri;
    }

    public static string NormalizeGraphApiVersion(string graphApiVersion)
    {
        if (string.IsNullOrWhiteSpace(graphApiVersion))
        {
            throw new InvalidOperationException("WhatsApp Graph API version is required.");
        }

        var version = graphApiVersion.Trim();
        if (version.StartsWith("v", StringComparison.OrdinalIgnoreCase))
        {
            version = version[1..];
        }

        var segments = version.Split('.', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (segments.Length is 0 or > 2 || segments.Any(segment => segment.Any(character => !char.IsDigit(character))))
        {
            throw new InvalidOperationException($"WhatsApp Graph API version '{graphApiVersion}' must look like '23.0' or 'v23.0'.");
        }

        return version;
    }
}
