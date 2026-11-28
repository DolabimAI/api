using DolApp.Application.Models;
namespace DolApp.Application.Interfaces;


/// Giriş hesabı işlemleri. Use case'ler hesabın nerede tutulduğunu (Supabase) bilmez;
/// implementasyon Infrastructure'dadır (SupabaseAuthClient).
/// Beklenen hatalar AppException olarak fırlatılır (email_taken, weak_password, same_password, invalid_credentials).
public interface IAuthService
{
    /// Doğrulanmış e-postayla yeni giriş hesabı açar ve hesabın id'sini döner.
    Task<Guid> CreateUserAsync(string email, string password, CancellationToken cancellationToken);

    /// Giriş hesabını siler. Hesap zaten yoksa hata vermez.
    Task DeleteUserAsync(Guid userId, CancellationToken cancellationToken);

    /// Hesabın şifresini değiştirir (yönetici yoluyla; mevcut şifre önceden SignInAsync ile kontrol edilmiş olmalı).
    /// Şifre zayıfsa 400 weak_password, eskisiyle aynıysa 400 same_password (AppException).
    Task UpdatePasswordAsync(Guid userId, string newPassword, CancellationToken cancellationToken);

    /// E-posta ve şifreyi kontrol eder; doğruysa token döner. 
    Task<AuthSession> SignInAsync(string email, string password, CancellationToken cancellationToken);
}