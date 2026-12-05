using DolApp.Application.UseCases.Admin.Export;

namespace DolApp.Tests.UseCases.Admin;

/// Ekip ucunun anahtar kontrolü (C10): ayar boşsa uç kapalı; başlık yoksa ya da yanlışsa ret; doğruysa izin.

public class AdminKeyCheckTests
{
    private const string ConfiguredKey = "deneme-anahtari-123";

    [Theory]
    [InlineData("", "")]                  // ayar boş, başlık boş: uç kapalı
    [InlineData("", "herhangi")]          // ayar boş: hiçbir anahtar açmaz
    [InlineData("   ", "   ")]            // ayar yalnızca boşluk: boş sayılır
    public void IsValid_WhenSettingIsEmpty_ReturnsFalse(string configuredKey, string providedKey)
    {
        Assert.False(AdminKeyCheck.IsValid(providedKey, configuredKey));
    }

    [Fact]
    public void IsValid_WhenHeaderIsMissing_ReturnsFalse()
    {
        Assert.False(AdminKeyCheck.IsValid(null, ConfiguredKey));
        Assert.False(AdminKeyCheck.IsValid(string.Empty, ConfiguredKey));
    }

    [Theory]
    [InlineData("deneme-anahtari-124")]    // son karakter farklı
    [InlineData("deneme-anahtari-12")]     // eksik karakter
    [InlineData("deneme-anahtari-1234")]   // fazla karakter
    [InlineData("DENEME-ANAHTARI-123")]    // büyük/küçük harf farklı
    [InlineData(" deneme-anahtari-123")]   // baştaki boşluk kırpılmaz
    public void IsValid_WhenKeyIsWrong_ReturnsFalse(string providedKey)
    {
        Assert.False(AdminKeyCheck.IsValid(providedKey, ConfiguredKey));
    }

    [Fact]
    public void IsValid_WhenKeyMatches_ReturnsTrue()
    {
        Assert.True(AdminKeyCheck.IsValid("deneme-anahtari-123", ConfiguredKey));
    }
}