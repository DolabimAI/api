using MediatR;

namespace DolApp.Application.UseCases.Admin.Export;

/// GET /api/admin/export isteği. AdminKey, X-Admin-Key başlığından gelir; kontrolü handler yapar (403).
/// Validator yoktur: anahtar hatası 400 değil 403 dönmelidir.

public class ExportRequest : IRequest<ExportResponse>
{
    public string? AdminKey { get; init; }
}