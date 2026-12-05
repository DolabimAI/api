using DolApp.Api.Middleware;
using DolApp.Application.UseCases.Comparisons.Common;
using DolApp.Application.UseCases.Comparisons.CompleteComparison;
using DolApp.Application.UseCases.Comparisons.CreateSession;
using DolApp.Application.UseCases.Comparisons.RejectBoth;
using DolApp.Application.UseCases.Comparisons.SelectOutfit;
using DolApp.Application.UseCases.Comparisons.SwapItem;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace DolApp.Api.Controllers;

/// Karşılaştırma uçları (/api/comparisons, C5–C8). Hepsi token ister (Program.cs'teki RequireAuthorization).
/// Hiçbir cevapta yöntem bilgisi (kural / öğrenen), left_method_id ya da sonuç değeri yoktur.
/// C5: sessions. C6: select, reject-both. C7: complete. C8: swap.

[ApiController]
[Route("api/comparisons")]
public class ComparisonsController : ControllerBase
{
    private readonly IMediator _mediator;

    public ComparisonsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// Kombin isteği: formdaki bağlamla iki kart (ya da iki yöntem aynı kombini seçtiyse tek kart).
    /// Kullanıcının tepki bekleyen önceki kartı TEPKISIZ olur. Hata olursa hiçbir şey yazılmaz.
    [HttpPost("sessions")]
    [ProducesResponseType<CreateSessionResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status502BadGateway)]
    public async Task<ActionResult<CreateSessionResponse>> CreateSession(
        CreateSessionRequest request, CancellationToken cancellationToken)
    {
        var createSessionResponse = await _mediator.Send(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, createSessionResponse);
    }

    /// Kart seçimi: kullanıcının ekranda seçtiği taraf ("left" / "right"). Cevapta seçilen kombin döner.
    /// Tek kartta 400, başkasının kartında 404, cevabı zaten kaydedilmiş kartta (çift tıklama dahil) 409.
    [HttpPost("{comparisonId}/select")]
    [ProducesResponseType<SelectOutfitResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<SelectOutfitResponse>> SelectOutfit(
        long comparisonId, SelectOutfitRequest request, CancellationToken cancellationToken)
    {
        request.ComparisonId = comparisonId;   // id adresten; gövdedeki alan yok sayılır ([JsonIgnore])
        var selectOutfitResponse = await _mediator.Send(request, cancellationToken);
        return Ok(selectOutfitResponse);
    }

    /// "İkisi de olmaz": kart HICBIRI olur ve aynı oturumda yeni kart gelir. Gövdesiz.
    /// 200 cevabı iki biçimden biridir: yeni kart (aşağıdaki şema, sessions'taki "comparison" ile aynı)
    /// ya da aday kalmadıysa { "noMoreCandidates": true }. Python hatasında 502 ve hiçbir şey değişmez.
    [HttpPost("{comparisonId}/reject-both")]
    [ProducesResponseType<ComparisonCard>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status502BadGateway)]
    public async Task<IActionResult> RejectBoth(long comparisonId, CancellationToken cancellationToken)
    {
        var rejectBothResponse = await _mediator.Send(new RejectBothRequest { ComparisonId = comparisonId }, cancellationToken);
        if (rejectBothResponse.NoMoreCandidates)
            return Ok(new { noMoreCandidates = true });
        return Ok(rejectBothResponse.Comparison);
    }

    /// Parça ya da aksesuar değiştirme: { "categoryId": 1 } ya da { "accessoryId": 40, "action": "change" | "remove" }.
    /// Seçilmiş kartta ya da tek kartta çalışır. 200 cevabı üç biçimden biridir: { newItem: { id, imageUrl } };
    /// uygun parça yoksa { newItem: null, noAlternative: true } (hiçbir şey yazılmaz); aksesuar kaldırmada { newItem: null }.
    /// Kategori ya da aksesuar bu kombinde yoksa 400 invalid_id; iki kart hâlâ ekrandaysa 409 not_selected; karar
    /// verilmişse 409 already_answered; Python hatasında 502 ve hiçbir şey yazılmaz.
    [HttpPost("{comparisonId}/swap")]
    [ProducesResponseType<SwapItemResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status502BadGateway)]
    public async Task<ActionResult<SwapItemResponse>> Swap(
        long comparisonId, SwapItemRequest request, CancellationToken cancellationToken)
    {
        request.ComparisonId = comparisonId;   // id adresten; gövdedeki alan yok sayılır ([JsonIgnore])
        var swapItemResponse = await _mediator.Send(request, cancellationToken);
        return Ok(swapItemResponse);
    }

    /// Son karar: { "decision": "liked" | "not_liked" }. Seçilmiş kartta ya da tek kartta çalışır.
    /// İki kart hâlâ ekrandaysa 409 not_selected; karar zaten verilmişse (çift tıklama dahil) 409 already_answered.
    /// Cevap { "completed": true }; sonuç değeri dönmez.
    [HttpPost("{comparisonId}/complete")]
    [ProducesResponseType<CompleteComparisonResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CompleteComparisonResponse>> Complete(
        long comparisonId, CompleteComparisonRequest request, CancellationToken cancellationToken)
    {
        request.ComparisonId = comparisonId;   // id adresten; gövdedeki alan yok sayılır ([JsonIgnore])
        var completeComparisonResponse = await _mediator.Send(request, cancellationToken);
        return Ok(completeComparisonResponse);
    }
}