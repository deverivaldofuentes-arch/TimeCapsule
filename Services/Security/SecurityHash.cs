using System.Security.Cryptography;
using System.Text;

namespace TimeCapsule.Services.Security;

public static class SecurityHash
{
    public static string Sha256(string value)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(value.Trim()));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    public static string Sha256NormalizedIdentifier(string identifier)
    {
        var value = identifier.Trim();
        var onlyDigits = new string(value.Where(char.IsDigit).ToArray());
        if (onlyDigits.Length >= 8 && value.Any(char.IsDigit))
        {
            value = onlyDigits;
        }
        else
        {
            value = value.ToLowerInvariant();
        }

        return Sha256(value);
    }

    public static string NormalizePhone(string phone)
    {
        var digits = new string(phone.Where(char.IsDigit).ToArray());
        return digits.Length == 0 ? string.Empty : $"+{digits}";
    }

    public static string MaskPhone(string phone)
    {
        var digits = new string(phone.Where(char.IsDigit).ToArray());
        if (digits.Length < 4)
        {
            return "****";
        }

        var visible = digits[^4..];
        return $"+*** *** {visible}";
    }
}
