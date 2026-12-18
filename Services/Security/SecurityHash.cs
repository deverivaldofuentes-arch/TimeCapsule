using System.Security.Cryptography;
using System.Text;

namespace TimeCapsule.Services.Security;

/// <summary>
/// Proporciona utilidades criptográficas y de normalización para identificadores y teléfonos.
/// </summary>
public static class SecurityHash
{
    /// <summary>
    /// Calcula el resumen SHA-256 hexadecimal del valor recibido.
    /// </summary>
    /// <param name="value">Entrada utilizada por Sha256.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public static string Sha256(string value)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(value.Trim()));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    /// <summary>
    /// Compara de forma segura un resumen esperado con el cálculo del valor recibido.
    /// </summary>
    /// <param name="expectedHash">Entrada utilizada por MatchesSha256.</param>
    /// <param name="value">Entrada utilizada por MatchesSha256.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public static bool MatchesSha256(string? expectedHash, string value)
    {
        if (string.IsNullOrWhiteSpace(expectedHash) || string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(expectedHash),
            Encoding.UTF8.GetBytes(Sha256(value)));
    }

    /// <summary>
    /// Normaliza un identificador y devuelve su resumen SHA-256.
    /// </summary>
    /// <param name="identifier">Entrada utilizada por Sha256NormalizedIdentifier.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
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

    /// <summary>
    /// Normaliza un número telefónico a su representación persistida.
    /// </summary>
    /// <param name="phone">Entrada utilizada por NormalizePhone.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
    public static string NormalizePhone(string phone)
    {
        var digits = new string(phone.Where(char.IsDigit).ToArray());
        return digits.Length == 0 ? string.Empty : $"+{digits}";
    }

    /// <summary>
    /// Devuelve una máscara segura del número telefónico para presentación.
    /// </summary>
    /// <param name="phone">Entrada utilizada por MaskPhone.</param>
    /// <returns>Resultado de la operación según el estado y las reglas de la implementación.</returns>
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
