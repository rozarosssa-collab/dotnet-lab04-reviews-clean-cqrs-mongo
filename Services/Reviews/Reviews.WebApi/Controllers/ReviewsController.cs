using System.Net.Mime;
using AutoMapper;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Reviews.Application.Commands.AddComment;
using Reviews.Application.Commands.CreateReview;
using Reviews.Application.Commands.DeleteReview;
using Reviews.Application.Commands.PublishReview;
using Reviews.Application.Commands.UpdateReview;
using Reviews.Application.Common.Models;
using Reviews.Application.Dto;
using Reviews.Application.Queries.GetProductStats;
using Reviews.Application.Queries.GetReviewById;
using Reviews.Application.Queries.GetReviewsList;
using Reviews.WebApi.Models;

namespace Reviews.WebApi.Controllers;

[Route("api/reviews")]
[Produces(MediaTypeNames.Application.Json)]
public sealed class ReviewsController(ISender sender, IMapper mapper) : ApiControllerBase(sender, mapper)
{
    /// <summary>Список відгуків: фільтри по товару й публікації, повнотекстовий пошук, пагінація.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<ReviewDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<ReviewDto>>> GetList(
        [FromQuery] ReviewsListRequest request, CancellationToken ct) =>
        Ok(await Sender.Send(Mapper.Map<GetReviewsListQuery>(request), ct));

    /// <summary>Відгук із коментарями. Версія документа повертається в заголовку ETag.</summary>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(ReviewDetailsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ReviewDetailsDto>> GetById(string id, CancellationToken ct)
    {
        var review = await Sender.Send(new GetReviewByIdQuery(id), ct);
        Response.Headers.ETag = ETagFor(review.Version);
        return Ok(review);
    }

    [HttpPost]
    [ProducesResponseType(typeof(string), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<string>> Create(CreateReviewRequest request, CancellationToken ct)
    {
        var id = await Sender.Send(Mapper.Map<CreateReviewCommand>(request), ct);
        return CreatedAtAction(nameof(GetById), new { id }, id);
    }

    /// <summary>
    /// Змінює оцінку й текст. Заголовок If-Match (версія з ETag) — необов'язковий: якщо вказаний
    /// і документ уже змінено, відповідь 409.
    /// </summary>
    [HttpPut("{id}")]
    [ProducesResponseType(typeof(ReviewDetailsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ReviewDetailsDto>> Update(
        string id, UpdateReviewRequest request, CancellationToken ct)
    {
        if (!TryReadIfMatch(out var expectedVersion))
        {
            ModelState.AddModelError("If-Match", "If-Match must contain the document version, e.g. \"3\"");
            return ValidationProblem(ModelState);
        }

        var updated = await Sender.Send(
            new UpdateReviewCommand(id, expectedVersion, request.Rating, request.Text), ct);

        Response.Headers.ETag = ETagFor(updated.Version);
        return Ok(updated);
    }

    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(string id, CancellationToken ct)
    {
        await Sender.Send(new DeleteReviewCommand(id), ct);
        return NoContent();
    }

    [HttpPost("{id}/publish")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Publish(string id, CancellationToken ct)
    {
        await Sender.Send(new PublishReviewCommand(id), ct);
        return NoContent();
    }

    [HttpPost("{id}/comments")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> AddComment(string id, AddCommentRequest request, CancellationToken ct)
    {
        await Sender.Send(new AddCommentCommand(id, request.CustomerId, request.Text), ct);
        return NoContent();
    }

    /// <summary>Денормалізована статистика товару: кількість і середня оцінка опублікованих відгуків.</summary>
    [HttpGet("stats/{productId:int}")]
    [ProducesResponseType(typeof(ProductStatsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProductStatsDto>> GetStats(int productId, CancellationToken ct) =>
        Ok(await Sender.Send(new GetProductStatsQuery(productId), ct));

    private static string ETagFor(int version) => $"\"{version}\"";

    private bool TryReadIfMatch(out int? version)
    {
        version = null;
        var header = Request.Headers.IfMatch.FirstOrDefault();
        if (string.IsNullOrWhiteSpace(header))
            return true;

        if (int.TryParse(header.Trim().Trim('"'), out var parsed))
        {
            version = parsed;
            return true;
        }

        return false;
    }
}
