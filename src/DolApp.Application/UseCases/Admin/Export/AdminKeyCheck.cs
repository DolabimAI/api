using System.Security.Cryptography;
using System.Text;

namespace DolApp.Application.UseCases.Admin.Export;

/// Ekip ucunun (C10) anahtar kontrolü. Veritabanına gitmez; birim testiyle denenir.
///   - Ayardaki anahtar (Admin:Key) boşsa uç kapalıdır: her istek reddedilir, başlık boş gelse bile.
///   - Başlık (X-Admin-Key) yoksa ya da boşsa reddedilir.
///   - Karşılaştırma sabit sürede yapılır: iki anahtarın SHA-256 özetleri FixedTimeEquals ile karşılaştırılır.
///     Böylece cevabın süresinden ne anahtarın kaç karakterinin tuttuğu ne de uzunluğu çıkarılabilir.

public static class AdminKeyCheck
{
    public static bool IsValid(string? providedKey, string? configuredKey)
    {
        if (string.IsNullOrWhiteSpace(configuredKey) || string.IsNullOrEmpty(providedKey))
            return false;

        var providedHash = SHA256.HashData(Encoding.UTF8.GetBytes(providedKey));
        var configuredHash = SHA256.HashData(Encoding.UTF8.GetBytes(configuredKey));
        return CryptographicOperations.FixedTimeEquals(providedHash, configuredHash);
    }
}