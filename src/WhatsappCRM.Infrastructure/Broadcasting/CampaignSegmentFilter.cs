using System.Text.Json;
using WhatsappCRM.Modules.Broadcasting.Contacts;

namespace WhatsappCRM.Infrastructure.Broadcasting;

internal sealed class CampaignSegmentFilter
{
    private readonly HashSet<string> _tagsAny;
    private readonly HashSet<string> _tagsAll;
    private readonly HashSet<string> _phoneNumbers;

    private CampaignSegmentFilter(
        string? source,
        HashSet<string> tagsAny,
        HashSet<string> tagsAll,
        HashSet<string> phoneNumbers)
    {
        Source = source;
        _tagsAny = tagsAny;
        _tagsAll = tagsAll;
        _phoneNumbers = phoneNumbers;
    }

    public string? Source { get; }

    public static CampaignSegmentFilter Parse(string? segmentFilterJson)
    {
        if (string.IsNullOrWhiteSpace(segmentFilterJson))
        {
            return Empty();
        }

        try
        {
            using var document = JsonDocument.Parse(segmentFilterJson);
            var root = document.RootElement;
            if (root.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
            {
                return Empty();
            }

            if (root.ValueKind != JsonValueKind.Object)
            {
                throw new InvalidOperationException("Campaign segment filter must be a JSON object.");
            }

            return new CampaignSegmentFilter(
                ReadString(root, "source"),
                ReadStringSet(root, "tagsAny"),
                ReadStringSet(root, "tagsAll"),
                ReadStringSet(root, "phoneNumbers"));
        }
        catch (JsonException exception)
        {
            throw new InvalidOperationException("Campaign segment filter is not valid JSON.", exception);
        }
    }

    public bool Matches(Contact contact)
    {
        if (!string.IsNullOrWhiteSpace(Source) &&
            !string.Equals(contact.Source, Source, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (_phoneNumbers.Count > 0 && !_phoneNumbers.Contains(contact.Phone))
        {
            return false;
        }

        if (_tagsAny.Count == 0 && _tagsAll.Count == 0)
        {
            return true;
        }

        var contactTags = ReadContactTags(contact.TagsJson);
        if (_tagsAll.Count > 0 && !_tagsAll.All(contactTags.Contains))
        {
            return false;
        }

        return _tagsAny.Count == 0 || _tagsAny.Any(contactTags.Contains);
    }

    private static CampaignSegmentFilter Empty() =>
        new(null, [], [], []);

    private static string? ReadString(JsonElement root, string propertyName)
    {
        if (!TryGetProperty(root, propertyName, out var property) ||
            property.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        var value = property.GetString();
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static HashSet<string> ReadStringSet(JsonElement root, string propertyName)
    {
        var values = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (!TryGetProperty(root, propertyName, out var property) ||
            property.ValueKind != JsonValueKind.Array)
        {
            return values;
        }

        foreach (var item in property.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.String)
            {
                continue;
            }

            var value = item.GetString();
            if (!string.IsNullOrWhiteSpace(value))
            {
                values.Add(value.Trim());
            }
        }

        return values;
    }

    private static bool TryGetProperty(JsonElement root, string propertyName, out JsonElement property)
    {
        foreach (var candidate in root.EnumerateObject())
        {
            if (string.Equals(candidate.Name, propertyName, StringComparison.OrdinalIgnoreCase))
            {
                property = candidate.Value;
                return true;
            }
        }

        property = default;
        return false;
    }

    private static HashSet<string> ReadContactTags(string tagsJson)
    {
        if (string.IsNullOrWhiteSpace(tagsJson))
        {
            return [];
        }

        try
        {
            var tags = JsonSerializer.Deserialize<List<string>>(tagsJson);
            return tags?
                .Where(tag => !string.IsNullOrWhiteSpace(tag))
                .Select(tag => tag.Trim())
                .ToHashSet(StringComparer.OrdinalIgnoreCase) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }
}
