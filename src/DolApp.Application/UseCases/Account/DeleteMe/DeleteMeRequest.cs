using MediatR;

namespace DolApp.Application.UseCases.Account.DeleteMe;

/// DELETE /api/me isteği (S10). Gövdesi yoktur; kullanıcı token'dan bulunur.

public class DeleteMeRequest : IRequest<DeleteMeResponse>
{
}