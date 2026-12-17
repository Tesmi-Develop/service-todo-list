using Microsoft.AspNetCore.Mvc;
using service_TODO_list.Contracts.CategoryDTOs;
using service_TODO_list.Contracts.NoteDTOs;
using service_TODO_list.Contracts.NoteDTOs;
using service_TODO_list.Contracts.Responses;
using service_TODO_list.Services;

namespace service_TODO_list.Controllers;

[ApiController]
[Route("notes")]
public sealed class NotesController(NoteService noteService): ControllerBase
{
    [HttpGet("{id:long}")]
    [ProducesResponseType<NoteDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(
        [FromRoute] long id, 
        CancellationToken cancellationToken)
    {
        var noteDto = await noteService.GetNote(id, cancellationToken);

        if (noteDto != null)
        {
            return Ok(noteDto);
        }
        
        var error = new ApiErrorResponse(
            Status: StatusCodes.Status404NotFound,
            Error: "Not Found",
            Message: "Note not found");
            
        return NotFound(error);
    }
    
    [HttpPost]
    [ProducesResponseType<NoteDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status415UnsupportedMediaType)]
    public async Task<IActionResult> Add(
        [FromBody] NoteInput noteInput, 
        CancellationToken cancellationToken)
    {
        var noteDto = await noteService.AddNote(noteInput, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, noteDto);
    }

    [HttpGet]
    [ProducesResponseType<NotePage>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetNotes(
        [FromQuery] long? userId, 
        [FromQuery] long? categoryId,
        [FromQuery] string? q,
        [FromQuery] bool? isPinned,
        [FromQuery] int page = 0,
        [FromQuery] int size = 20,
        [FromQuery] string sort = "id,asc",
        CancellationToken cancellationToken = default)
    {
        var notePage = await noteService.GetNotes(
            page: page,
            size: size,
            sort: sort,
            userId: userId,
            categoryId: categoryId,
            isPinned: isPinned,
            q: q,
            cancellationToken: cancellationToken);
        
        return Ok(notePage);
    }
    
    [HttpPut("{id:long}")]
    [ProducesResponseType<NoteDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status415UnsupportedMediaType)]
    public async Task<IActionResult> Put(
        [FromRoute] long id,
        [FromBody] NoteInput noteInput, 
        CancellationToken cancellationToken)
    {
        var noteDto = await noteService.PutNote(id, noteInput, cancellationToken);
        
        if (noteDto != null)
        {
            return Ok(noteDto);
        }
        
        var error = new ApiErrorResponse(
            Status: StatusCodes.Status404NotFound,
            Error: "Not Found",
            Message: "Note not found");
            
        return NotFound(error);
    }
    
    [HttpDelete("{id:long}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RemoveById(
        [FromRoute] long id, 
        CancellationToken cancellationToken)
    {
        var noteDto = await noteService.RemoveNote(id, cancellationToken);

        if (noteDto != null)
        {
            return NoContent();
        }
        
        var error = new ApiErrorResponse(
            Status: StatusCodes.Status404NotFound,
            Error: "Not Found",
            Message: "Note not found");
            
        return NotFound(error);
    }
    
    [HttpPatch("{id:long}")]
    [ProducesResponseType<NoteDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status415UnsupportedMediaType)]
    public async Task<IActionResult> Patch(
        [FromRoute] long id,
        [FromBody] NotePatch notePatch, 
        CancellationToken cancellationToken)
    {
        var noteDto = await noteService.PatchNote(id, notePatch, cancellationToken);
        
        if (noteDto != null)
        {
            return Ok(noteDto);
        }
        
        var error = new ApiErrorResponse(
            Status: StatusCodes.Status404NotFound,
            Error: "Not Found",
            Message: "Note not found");
            
        return NotFound(error);
    }
}