using Microsoft.AspNetCore.Mvc;
using TicketDesk.Api.Dtos;
using TicketDesk.Api.Models;
using TicketDesk.Api.Services;

namespace TicketDesk.Api.Controllers;

// ≈ @RestController @RequestMapping("/api/tickets")
// [controller] est remplacé par le nom de la classe sans "Controller" → /api/tickets
[ApiController]
[Route("api/[controller]")]
public class TicketsController(ITicketService service) : ControllerBase
{
    // GET /api/tickets?status=Open&assignedTo=alice   (≈ @GetMapping + @RequestParam)
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<TicketResponse>>> List(
        [FromQuery] TicketStatus? status, [FromQuery] string? assignedTo)
        => Ok(await service.ListAsync(status, assignedTo));

    // GET /api/tickets/5   (≈ @GetMapping("/{id}") + @PathVariable)
    // ":int" = contrainte de route : "abc" donnera 404, pas une erreur de conversion
    [HttpGet("{id:int}")]
    public async Task<ActionResult<TicketResponse>> Get(int id)
        => Ok(await service.GetAsync(id));

    // POST /api/tickets   (≈ @PostMapping + @RequestBody @Valid)
    [HttpPost]
    public async Task<ActionResult<TicketResponse>> Create(CreateTicketRequest request)
    {
        var created = await service.CreateAsync(request);
        // 201 Created + en-tête Location (≈ ResponseEntity.created(uri).body(...))
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}/assign")]
    public async Task<ActionResult<TicketResponse>> Assign(int id, AssignTicketRequest request)
        => Ok(await service.AssignAsync(id, request.Technician));

    [HttpPut("{id:int}/status")]
    public async Task<ActionResult<TicketResponse>> ChangeStatus(int id, UpdateStatusRequest request)
        => Ok(await service.ChangeStatusAsync(id, request.Status));

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        await service.DeleteAsync(id);
        return NoContent();   // 204
    }

    [HttpGet("stats")]
    public async Task<ActionResult<TicketStats>> Stats() => Ok(await service.GetStatsAsync());
}
