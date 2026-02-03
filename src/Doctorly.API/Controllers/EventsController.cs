using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Doctorly.Application.Commands;
using Doctorly.Application.DTOs;
using Doctorly.Application.Queries;
using Doctorly.Application.Services;
using Doctorly.Application.Validators;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Doctorly.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Produces("application/json")]
    public class EventsController : ControllerBase
    {
        private readonly EventService _eventService;
        private readonly CreateEventCommandValidator _createValidator;
        private readonly UpdateEventCommandValidator _updateValidator;
        private readonly RespondToEventCommandValidator _respondValidator;

        public EventsController(
            EventService eventService,
            CreateEventCommandValidator createValidator,
            UpdateEventCommandValidator updateValidator,
            RespondToEventCommandValidator respondValidator)
        {
            _eventService = eventService ?? throw new ArgumentNullException(nameof(eventService));
            _createValidator = createValidator ?? throw new ArgumentNullException(nameof(createValidator));
            _updateValidator = updateValidator ?? throw new ArgumentNullException(nameof(updateValidator));
            _respondValidator = respondValidator ?? throw new ArgumentNullException(nameof(respondValidator));
        }

        [HttpPost]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<CalendarEventDto>> CreateEvent([FromBody] CreateEventCommand command)
        {
            var validationResult = await _createValidator.ValidateAsync(command);
            if (!validationResult.IsValid)
            {
                return BadRequest(validationResult.Errors);
            }

            var result = await _eventService.CreateEventAsync(command);
            return CreatedAtAction(nameof(GetEventById), new { id = result.Id }, result);
        }

        [HttpPut("{id}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<CalendarEventDto>> UpdateEvent(Guid id, [FromBody] UpdateEventCommand command)
        {
            if (id != command.Id)
            {
                return BadRequest(new { error = "ID mismatch" });
            }

            var validationResult = await _updateValidator.ValidateAsync(command);
            if (!validationResult.IsValid)
            {
                return BadRequest(validationResult.Errors);
            }

            var result = await _eventService.UpdateEventAsync(command);
            return Ok(result);
        }

        [HttpDelete("{id}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult> DeleteEvent(Guid id)
        {
            await _eventService.DeleteEventAsync(new DeleteEventCommand { Id = id });
            return NoContent();
        }

        [HttpGet("{id}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<CalendarEventDto>> GetEventById(Guid id)
        {
            var result = await _eventService.GetEventByIdAsync(new GetEventByIdQuery { Id = id });
            return Ok(result);
        }

        [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public async Task<ActionResult<IEnumerable<CalendarEventDto>>> GetAllEvents(
            [FromQuery] DateTime? startDate,
            [FromQuery] DateTime? endDate)
        {
            var query = new GetAllEventsQuery
            {
                StartDate = startDate,
                EndDate = endDate
            };

            var results = await _eventService.GetAllEventsAsync(query);
            return Ok(results);
        }

        [HttpGet("search")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public async Task<ActionResult<IEnumerable<CalendarEventDto>>> SearchEvents([FromQuery] string searchTerm)
        {
            var query = new SearchEventsQuery { SearchTerm = searchTerm };
            var results = await _eventService.SearchEventsAsync(query);
            return Ok(results);
        }

        [HttpPost("{id}/respond")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult> RespondToEvent(Guid id, [FromBody] RespondToEventCommand command)
        {
            if (id != command.EventId)
            {
                return BadRequest(new { error = "ID mismatch" });
            }

            var validationResult = await _respondValidator.ValidateAsync(command);
            if (!validationResult.IsValid)
            {
                return BadRequest(validationResult.Errors);
            }

            await _eventService.RespondToEventAsync(command);
            return Ok(new { message = "Response recorded successfully" });
        }
    }
}
