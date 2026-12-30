using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StageFlow.Api.Auth;
using StageFlow.Api.Contracts.Festivals;
using StageFlow.Api.Contracts.TicketTypes;
using StageFlow.Application.Festivals;
using StageFlow.Application.Festivals.Exceptions;
using StageFlow.Application.TicketTypes;
using StageFlow.Domain.Festival;

namespace StageFlow.Api.Controllers;

[ApiController]
[Authorize]
[Route("festivals")]
public class FestivalsController(
    CreateFestivalService createFestivalService,
    GetFestivalService getFestivalService,
    UpdateFestivalService updateFestivalService,
    ChangeFestivalStatusService changeStatusService,
    DeleteFestivalService deleteFestivalService,
    GetPublicFestivalsService getPublicFestivalsService,
    GetPublicTicketTypesService getPublicTicketTypesService) : ControllerBase
{
    private static FestivalResponse ToResponse(Festival festival) => new()
    {
        Id = festival.Id,
        OrganizerId = festival.OrganizerId,
        Name = festival.Name,
        Description = festival.Description,
        Location = festival.Location,
        StartDate = festival.StartDate,
        EndDate = festival.EndDate,
        Status = festival.Status,
        TimeZone = festival.TimeZone
    };

    private static PublicFestivalResponse ToPublicResponse(Festival festival) => new()
    {
        Id = festival.Id,
        Name = festival.Name,
        Description = festival.Description,
        Location = festival.Location,
        StartDate = festival.StartDate,
        EndDate = festival.EndDate,
        TimeZone = festival.TimeZone
    };

    private static PublicTicketTypeResponse ToPublicTicketTypeResponse(TicketTypeAvailability item) 
        => new()
        {
            Id = item.TicketType.Id,
            Name = item.TicketType.Name,
            Price = item.TicketType.Price,
            Available = item.Available
        };

    [HttpPost]
    public async Task<ActionResult<FestivalResponse>> Create(CreateFestivalRequest request)
    {
        if(!User.TryGetUserId(out var organizerId)) return Unauthorized();

        try
        {
            var festival = await createFestivalService.CreateAsync(
                organizerId,
                request.Name,
                request.Description,
                request.Location,
                request.StartDate,
                request.EndDate,
                request.TimeZone
            );

            var response = ToResponse(festival);

            return Created($"/festivals/{response.Id}", response);
        }
        catch(FestivalValidationException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<FestivalResponse>> Get(Guid id)
    {
        var festival = await getFestivalService.GetByIdAsync(id);

        return festival is null ? NotFound() : Ok(ToResponse(festival));
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<FestivalResponse>> Update(Guid id, UpdateFestivalRequest request)
    {
        if(!User.TryGetUserId(out var userId)) return Unauthorized();

        try
        {
            var updatedFestival = await updateFestivalService.UpdateAsync(
                id,
                userId,
                request.Name,
                request.Description,
                request.Location,
                request.StartDate,
                request.EndDate,
                request.TimeZone
            );

            return Ok(ToResponse(updatedFestival));
        }
        catch (FestivalNotFoundException notFoundEx)
        {
            return NotFound(notFoundEx.Message);
        }
        catch (FestivalAccessDeniedException)
        {
            return Forbid();
        }
        catch (FestivalValidationException validationEx)
        {
            return BadRequest(validationEx.Message);
        }
    }

    [HttpGet("mine")]
    public async Task<ActionResult<List<FestivalResponse>>> GetMine()
    {
        if(!User.TryGetUserId(out var userId)) return Unauthorized();

        var festivals = await getFestivalService.GetByOrganizerAsync(userId);

        return Ok(festivals.Select(ToResponse).ToList());
    }

    [HttpPost("{id:guid}/status")]
    public async Task<ActionResult<FestivalResponse>> ChangeStatus(Guid id, ChangeFestivalStatusRequest request)
    {
        if(!User.TryGetUserId(out var userId)) return Unauthorized();

        try
        {
            var festival = await changeStatusService.ChangeStatusAsync(id, userId, request.Status);

            return Ok(ToResponse(festival));
        }
        catch (FestivalNotFoundException)
        {
            return NotFound();
        }
        catch (FestivalAccessDeniedException)
        {
            return Forbid();
        }
        catch (FestivalStatusTransitionException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult> DeleteFestival(Guid id)
    {
        if(!User.TryGetUserId(out var userId)) return Unauthorized();

        try
        {
            await deleteFestivalService.DeleteAsync(id, userId);
            return NoContent();
        }
        catch (FestivalNotFoundException)
        {
            return NotFound();
        }
        catch (FestivalAccessDeniedException)
        {
            return Forbid();
        }
        catch (FestivalDeletionNotAllowedException ex)
        {
            return Conflict(ex.Message);
        }
    }

    [AllowAnonymous]
    [HttpGet("public")]
    public async Task<ActionResult<List<PublicFestivalResponse>>> GetPublic()
    {
        var festivals = await getPublicFestivalsService.GetPublicAsync();

        return Ok(festivals.Select(ToPublicResponse).ToList());
    }

    [AllowAnonymous]
    [HttpGet("public/{id:guid}")]
    public async Task<ActionResult<PublicFestivalResponse>> GetPublicById(Guid id)
    {
        var festival = await getPublicFestivalsService.GetPublicByIdAsync(id);

        if(festival is null) return NotFound();

        return Ok(ToPublicResponse(festival));
    }

    [AllowAnonymous]
    [HttpGet("public/{id:guid}/ticket-types")]
    public async Task<ActionResult<List<PublicTicketTypeResponse>>> GetPublicTicketTypes(Guid id)
    {
        try
        {
            var ticketTypes = await getPublicTicketTypesService.GetByFestivalAsync(id);
            var ticketTypesResponse = ticketTypes.Select(ToPublicTicketTypeResponse).ToList();

            return Ok(ticketTypesResponse);
        }
        catch (FestivalNotFoundException)
        {
            return NotFound();
        }
    }
}