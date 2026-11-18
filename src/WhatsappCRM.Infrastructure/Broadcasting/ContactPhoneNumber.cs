using System.Text.RegularExpressions;

namespace WhatsappCRM.Infrastructure.Broadcasting;

internal static partial class ContactPhoneNumber
{
    public static string Normalize(string phone)
    {
        if (string.IsNullOrWhiteSpace(phone))
        {
            throw new InvalidContactPhoneNumberException("Phone number is required.");
        }

        var trimmed = phone.Trim();
        if (!E164PhoneNumber().IsMatch(trimmed))
        {
            throw new InvalidContactPhoneNumberException("Phone number must be E.164 with country code, using 8 to 15 digits and an optional leading '+'.");
        }

        return trimmed.StartsWith('+') ? trimmed[1..] : trimmed;
    }

    [GeneratedRegex(@"^\+?[1-9]\d{7,14}$", RegexOptions.CultureInvariant)]
    private static partial Regex E164PhoneNumber();
}
