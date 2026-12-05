using DolApp.Application.UseCases.Admin.Export;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DolApp.Api.Controllers;

/// Ekip uçları. Token istemez ([AllowAnonymous]); koruması X-Admin-Key başlığıdır (anahtar yanlışsa 403).

[ApiController]
[Route("api/admin")]
[AllowAnonymous]
public class AdminController : ControllerBase
{
    private readonly IMediator _mediator;

    public AdminController(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// Araştırma verisinin zip'i (C10): 7 veri dosyası ve 4 liste tablosu, CSV.
    [HttpGet("export")]
    public async Task<IActionResult> Export(
        [FromHeader(Name = "X-Admin-Key")] string? adminKey, CancellationToken cancellationToken)
    {
        var exportResponse = await _mediator.Send(new ExportRequest { AdminKey = adminKey }, cancellationToken);
        return File(exportResponse.Content, "application/zip", exportResponse.FileName);
    }
}