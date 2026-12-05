namespace DolApp.Application.Options;

/// appsettings > Admin bölümü. Ekip ucunun (C10, GET /api/admin/export) anahtarı; istek X-Admin-Key başlığında taşır.
/// Anahtar yalnızca yerel ayar dosyasında durur, depoya girmez. Boşsa uç her isteğe 403 döner (kapalı).

public class AdminOptions
{
    public string Key { get; init; } = string.Empty;
}