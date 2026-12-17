using Microsoft.AspNetCore.Mvc;
using service_TODO_list.Contracts.CategoryDTOs;
using service_TODO_list.Contracts.ReminderDTOs;
using service_TODO_list.Contracts.ReminderDTOs;
using service_TODO_list.Contracts.Responses;
using service_TODO_list.Services;

namespace service_TODO_list.Controllers;

[ApiController]
public sealed class RemindersController(ReminderService reminderService): ControllerBase
{
    [HttpGet("/reminders/{id:long}")]
    [ProducesResponseType<ReminderDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(
        [FromRoute] long id, 
        CancellationToken cancellationToken)
    {
        var reminderDto = await reminderService.GetReminder(id, cancellationToken);

        if (reminderDto != null)
        {
            return Ok(reminderDto);
        }
        
        var error = new ApiErrorResponse(
            Status: StatusCodes.Status404NotFound,
            Error: "Not Found",
            Message: "Reminder not found");
            
        return NotFound(error);
    }
    
    [HttpPost("/notes/{id:long}/reminders")]
    [ProducesResponseType<ReminderDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status415UnsupportedMediaType)]
    public async Task<IActionResult> Add(
        [FromRoute] long id,
        [FromBody] ReminderInput reminderInput, 
        CancellationToken cancellationToken)
    {
        var reminderDto = await reminderService.AddReminder(id, reminderInput, cancellationToken);
        
        if (reminderDto != null)
        {
            return StatusCode(StatusCodes.Status201Created, reminderDto);
        }

        return NotFound(new ApiErrorResponse(
            Status: StatusCodes.Status404NotFound,
            Error: "Not Found",
            Message: "Note not found"));
    }

    [HttpGet("/notes/{id:long}/reminders")]
    [ProducesResponseType<ReminderPage>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetReminders(
        [FromRoute] long id,
        [FromQuery] string? status,
        [FromQuery] int page = 0,
        [FromQuery] int size = 20,
        CancellationToken cancellationToken = default)
    {
        var reminderPage = await reminderService.GetReminders(
            page: page,
            size: size,
            status: status,
            noteId: id,
            cancellationToken: cancellationToken);
        
        if (reminderPage != null)
        {
            return Ok(reminderPage);
        }

        return NotFound(new ApiErrorResponse(
            Status: StatusCodes.Status404NotFound,
            Error: "Not Found",
            Message: "Note not found"));
    }
    
    [HttpDelete("/reminders/{id:long}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RemoveById(
        [FromRoute] long id, 
        CancellationToken cancellationToken)
    {
        var reminderDto = await reminderService.RemoveReminder(id, cancellationToken);

        if (reminderDto != null)
        {
            return NoContent();
        }
        
        var error = new ApiErrorResponse(
            Status: StatusCodes.Status404NotFound,
            Error: "Not Found",
            Message: "Reminder not found");
            
        return NotFound(error);
    }
    
    [HttpPatch("/reminders/{id:long}/status")]
    [ProducesResponseType<ReminderDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status415UnsupportedMediaType)]
    public async Task<IActionResult> PatchStatus(
        [FromRoute] long id,
        [FromBody] ReminderStatusInput reminderStatusInput, 
        CancellationToken cancellationToken)
    {
        var reminderDto = await reminderService.ChangeReminderStatus(
            id, 
            reminderStatusInput, 
            cancellationToken);
        
        if (reminderDto != null)
        {
            return Ok(reminderDto);
        }
        
        var error = new ApiErrorResponse(
            Status: StatusCodes.Status404NotFound,
            Error: "Not Found",
            Message: "Reminder not found");
            
        return NotFound(error);
    }
}