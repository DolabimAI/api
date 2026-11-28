using MediatR;

namespace DolApp.Application.UseCases.Account.ChangePassword;

/// POST /api/me/password isteği. Örnek: { "currentPassword": "••••••••", "newPassword": "••••••••" }
/// Kullanıcı token'dan bulunur.

public class ChangePasswordRequest : IRequest<ChangePasswordResponse>
{
    public string? CurrentPassword { get; set; }
    public string? NewPassword { get; set; }
}