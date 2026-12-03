using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TicketTracker.Api.Data;
using TicketTracker.Api.Dtos;
using TicketTracker.Api.Models;
using TicketTracker.Api.Services;

namespace TicketTracker.Api.Controllers;

// [ApiController] validates input automatically and returns 400 with the errors.
// Errors use the application/problem+json content type, so there is no [Produces] attribute forcing application/json.
// [Authorize]: every route here needs a valid token, otherwise the API returns 401.
[ApiController]
[Authorize]
[Route("api/tickets")]
public class TicketsController : ControllerBase
{
    private readonly TicketService _tickets;

    public TicketsController(TicketService tickets)
    {
        _tickets = tickets;
    }

    // GET /api/tickets?status=open&search=login&page=1&page_size=20
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest, "application/problem+json")]
    public async Task<ActionResult<PagedResponse<TicketResponse>>> List(
        [FromQuery] string? status,
        [FromQuery, StringLength(120, ErrorMessage = "Search must be 120 characters or fewer.")] string? search,
        [FromQuery, Range(1, 1_000_000, ErrorMessage = "Page must be between 1 and 1,000,000.")] int page = 1,
        [FromQuery(Name = "page_size"), Range(1, 100, ErrorMessage = "Page size must be between 1 and 100.")] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        TicketStatus? statusFilter = null;
        if (status is not null)
        {
            if (!TicketEnumText.TryParseStatus(status, out var parsedStatus))
            {
                ModelState.AddModelError("status", "Status must be open, in_progress or closed.");
                return ValidationProblem(ModelState);
            }

            statusFilter = parsedStatus;
        }

        return await _tickets.ListAsync(statusFilter, search, page, pageSize, cancellationToken);
    }

    // GET /api/tickets/summary
    [HttpGet("summary")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<TicketSummaryResponse>> Summary(CancellationToken cancellationToken)
    {
        return await _tickets.GetSummaryAsync(cancellationToken);
    }

    // GET /api/tickets/5. ":int" means this route only matches whole numbers.
    [HttpGet("{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<TicketResponse>> Get(int id, CancellationToken cancellationToken)
    {
        var ticket = await _tickets.GetAsync(id, cancellationToken);
        if (ticket is null)
        {
            return TicketNotFound(id);
        }

        return ticket;
    }

    // POST /api/tickets. The JSON body becomes a SaveTicketRequest.
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest, "application/problem+json")]
    public async Task<ActionResult<TicketResponse>> Create(
        SaveTicketRequest request, CancellationToken cancellationToken)
    {
        var ticket = await _tickets.CreateAsync(request, cancellationToken);
        // 201 Created, with a Location header pointing to GET /api/tickets/{id}.
        return CreatedAtAction(nameof(Get), new { id = ticket.Id }, ticket);
    }

    // PUT /api/tickets/5 replaces the title, description and priority.
    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<TicketResponse>> Update(
        int id, SaveTicketRequest request, CancellationToken cancellationToken)
    {
        var ticket = await _tickets.UpdateAsync(id, request, cancellationToken);
        if (ticket is null)
        {
            return TicketNotFound(id);
        }

        return ticket;
    }

    // PATCH /api/tickets/5/status changes only the status.
    [HttpPatch("{id:int}/status")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<TicketResponse>> UpdateStatus(
        int id, UpdateTicketStatusRequest request, CancellationToken cancellationToken)
    {
        var ticket = await _tickets.UpdateStatusAsync(id, request.Status, cancellationToken);
        if (ticket is null)
        {
            return TicketNotFound(id);
        }

        return ticket;
    }

    // DELETE /api/tickets/5 returns 204 No Content when it works.
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        if (!await _tickets.DeleteAsync(id, cancellationToken))
        {
            return TicketNotFound(id);
        }

        return NoContent();
    }

    // A 404 response with a ProblemDetails body that says which ticket was missing.
    private ObjectResult TicketNotFound(int id) =>
        Problem(statusCode: StatusCodes.Status404NotFound, title: "Ticket not found", detail: $"No ticket has ID {id}.");
}
