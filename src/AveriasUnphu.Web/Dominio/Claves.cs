using System.Security.Cryptography;

namespace AveriasUnphu.Web.Dominio;

/// <summary>
/// Contraseñas de los usuarios. Nunca se guardan en texto plano: se guarda un hash PBKDF2-SHA256
/// con una sal aleatoria por usuario. Formato: PBKDF2-SHA256$iteraciones$sal(base64)$hash(base64).
/// </summary>
public static class Claves
{
    private const string Algoritmo = "PBKDF2-SHA256";
    private const int Iteraciones = 100_000;
    private const int BytesSal = 16;
    private const int BytesHash = 32;

    /// <summary>Calcula el hash que se guarda en usuarios.clave_hash.</summary>
    public static string Hash(string clave)
    {
        var sal = RandomNumberGenerator.GetBytes(BytesSal);
        var hash = Rfc2898DeriveBytes.Pbkdf2(clave, sal, Iteraciones, HashAlgorithmName.SHA256, BytesHash);
        return $"{Algoritmo}${Iteraciones}${Convert.ToBase64String(sal)}${Convert.ToBase64String(hash)}";
    }

    /// <summary>Indica si la contraseña escrita corresponde al hash guardado.</summary>
    public static bool Verificar(string clave, string? guardado)
    {
        if (string.IsNullOrEmpty(clave) || string.IsNullOrEmpty(guardado)) return false;

        var partes = guardado.Split('$');
        if (partes.Length != 4 || partes[0] != Algoritmo
            || !int.TryParse(partes[1], out var iteraciones) || iteraciones < 10_000)
            return false;

        byte[] sal, esperado;
        try
        {
            sal = Convert.FromBase64String(partes[2]);
            esperado = Convert.FromBase64String(partes[3]);
        }
        catch (FormatException)
        {
            return false;
        }

        var calculado = Rfc2898DeriveBytes.Pbkdf2(clave, sal, iteraciones, HashAlgorithmName.SHA256, esperado.Length);
        // Comparación en tiempo constante, para no dar pistas por el tiempo de respuesta.
        return CryptographicOperations.FixedTimeEquals(calculado, esperado);
    }
}
