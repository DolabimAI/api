using DolApp.Application.UseCases.Account.AcceptOnboarding;
using DolApp.Application.UseCases.Account.ChangePassword;
using DolApp.Application.UseCases.Account.DeleteMe;
using DolApp.Application.UseCases.Account.GetMe;
using DolApp.Application.UseCases.Account.UpdateMe;
using DolApp.Api.Middleware;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace DolApp.Api.Controllers;

/// Giriş yapmış kullanıcının kendi hesabıyla ilgili uçlar (/api/me).
/// [AllowAnonymous] yok: Program.cs'teki RequireAuthorization sayesinde hepsi token ister.

[ApiController]
[Route("api/me")]
public class MeController : ControllerBase
{
    private readonly IMediator _mediator;

    public MeController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    public async Task<ActionResult<GetMeResponse>> GetMe(CancellationToken cancellationToken)
    {
        var getMeResponse = await _mediator.Send(new GetMeRequest(), cancellationToken);
        return Ok(getMeResponse);
    }

    [HttpPatch]
    public async Task<ActionResult<GetMeResponse>> UpdateMe(
    UpdateMeRequest request, CancellationToken cancellationToken)
    {
        var updateMeResponse = await _mediator.Send(request, cancellationToken);
        return Ok(updateMeResponse);
    }

    [HttpPost("onboarding")]
    public async Task<IActionResult> AcceptOnboarding(CancellationToken cancellationToken)
    {
        await _mediator.Send(new AcceptOnboardingRequest(), cancellationToken);
        return NoContent();
    }

    /// Şifre değiştirme: { "currentPassword", "newPassword" }. Başarıda 204.
    /// Mevcut şifre yanlışsa 401 invalid_credentials (oturum sonu değil); yeni şifre zayıfsa 400 weak_password,
    /// mevcut şifreyle aynıysa 400 same_password.
    [HttpPost("password")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        await _mediator.Send(request, cancellationToken);
        return NoContent();
    }

    /// Hesabı siler (S10): görseller, giriş hesabı, users satırı (kişisel bilgiler boşaltılır, is_deleted).
    /// Başarıda 204. Bir adım yarıda kalırsa 502 account_deletion_failed; tekrar çağrı kalan adımları tamamlar.
    [HttpDelete]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status502BadGateway)]
    public async Task<IActionResult> DeleteMe(CancellationToken cancellationToken)
    {
        await _mediator.Send(new DeleteMeRequest(), cancellationToken);
        return NoContent();
    }
}