using DolApp.Application.Interfaces;
using DolApp.Core.Errors;
using MediatR;

namespace DolApp.Application.UseCases.Account.ChangePassword;

/// Şifre değiştirme (Profil). Akış:
///   1) Kullanıcının e-postası users tablosundan okunur.
///   2) Mevcut şifre Supabase'e giriş denenerek kontrol edilir; yanlışsa 401 invalid_credentials.
///      Uygulama bu 401'i oturum sonu saymaz (yalnızca unauthorized Giriş'e döndürür; API belgesi, A9).
///   3) Yeni şifre Supabase'e yazılır; zayıfsa 400 weak_password.
/// Veritabanına hiçbir şey yazılmaz. Açık oturumun token'ı süresi dolana kadar geçerli kalır.

public class ChangePasswordHandler : IRequestHandler<ChangePasswordRequest, ChangePasswordResponse>
{
    private readonly ICurrentUser _currentUser;
    private readonly IUserRepository _userRepository;
    private readonly IAuthService _authService;

    public ChangePasswordHandler(ICurrentUser currentUser, IUserRepository userRepository, IAuthService authService)
    {
        _currentUser = currentUser;
        _userRepository = userRepository;
        _authService = authService;
    }

    public async Task<ChangePasswordResponse> Handle(ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        // 1) E-posta
        var user = await _userRepository.GetActiveByIdAsync(_currentUser.UserId, cancellationToken);
        if (user?.Email is null)
            throw new AppException(401, ErrorCodes.Unauthorized, ErrorMessages.Unauthorized);

        // 2) Mevcut şifre (yanlışsa SignInAsync 401 invalid_credentials fırlatır)
        await _authService.SignInAsync(user.Email, request.CurrentPassword!, cancellationToken);

        // 3) Yeni şifre
        await _authService.UpdatePasswordAsync(user.Id, request.NewPassword!, cancellationToken);

        return new ChangePasswordResponse();
    }
}