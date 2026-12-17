using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StageFlow.Api.Auth;
using StageFlow.Api.Contracts.Stages;
using StageFlow.Api.Contracts.TicketTypes;
using StageFlow.Application.Festivals.Exceptions;
using StageFlow.Application.Stages;
using StageFlow.Application.Stages.Exceptions;
using StageFlow.Application.TicketTypes;
using StageFlow.Application.TicketTypes.Exceptions;
using StageFlow.Domain.Festival;

namespace StageFlow.Api.Controllers;

[ApiController]
[Authorize]
[Route("festivals/{festivalId:guid}/ticket-types")]
public class TicketTypeController(
    CreateTicketTypeService createTicketTypeService,
    GetTicketTypesService getTicketTypesService) : ControllerBase
{
    private static TicketTypeResponse ToResponse(TicketType ticketType) => new()
    {
      Id = ticketType.Id,
      FestivalId = ticketType.FestivalId,
      Name = ticketType.Name,
      Price = ticketType.Price,
      TotalQuantity = ticketType.TotalQuantity
    };

    [HttpPost]
    public async Task<ActionResult<TicketTypeResponse>> Create(Guid festivalId, CreateTicketTypeRequest request)
    {
        if(!User.TryGetUserId(out var userId)) return Unauthorized();

        if(request.Price is null) return BadRequest("Price is required");

        try
        {
            var ticketType = await createTicketTypeService.CreateAsync(
                festivalId, userId, request.Name, request.Price.Value, request.TotalQuantity
            );

            var response = ToResponse(ticketType);

            return Created($"/festivals/{festivalId}/ticket-types/{ticketType.Id}", response);
        }
        catch (FestivalNotFoundException notFoundEx)
        {
            return NotFound(notFoundEx.Message);
        }
        catch (FestivalAccessDeniedException)
        {
            return Forbid();
        }
        catch (TicketTypeValidationException ticketTypeValidationEx)
        {
            return BadRequest(ticketTypeValidationEx.Message);
        }
        catch (TicketTypeAlreadyExistsException ticketTypeExistsEx)
        {
            return Conflict(ticketTypeExistsEx.Message);
        }
    }

    [HttpGet]
    public async Task<ActionResult<List<TicketTypeResponse>>> GetByFestival(Guid festivalId)
    {
        try
        {
            var ticketTypes = await getTicketTypesService.GetByFestivalAsync(festivalId);

            return Ok(ticketTypes.Select(ToResponse).ToList());
        }
        catch (FestivalNotFoundException)
        {
            return NotFound();
        }
    }
}