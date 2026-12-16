using Microsoft.AspNetCore.Mvc;
using service_TODO_list.Contracts;
using service_TODO_list.Contracts.Responses;
using service_TODO_list.Contracts.UserDTOs;
using service_TODO_list.Exceptions;
using service_TODO_list.Services;

namespace service_TODO_list.Controllers;

[ApiController]
[Route("users")]
public sealed class UsersController(UserService userService) : ControllerBase
{
    [HttpGet("{id:long}")]
    [ProducesResponseType<UserDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(
        [FromQuery] long id, 
        CancellationToken cancellationToken)
    {
        var userDto = await userService.GetUser(id, cancellationToken);

        if (userDto == null)
        {
            var error = new ApiErrorResponse(
                Status: StatusCodes.Status404NotFound,
                Error: "Not Found",
                Message: "User not found");
            
            return StatusCode(StatusCodes.Status404NotFound, error);
        }
        
        return Ok(userDto);
    }
    
    [HttpPost]
    [ProducesResponseType<UserDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status415UnsupportedMediaType)]
    public async Task<IActionResult> Add(
        [FromQuery] UserInputDto userInputDto,
        CancellationToken cancellationToken)
    {
        userInputDto = new UserInputDto(
            Username: userInputDto.Username.Trim(), 
            Email: userInputDto.Email.Trim()
            );
        var userDto = await userService.AddUser(userInputDto, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, userDto);
    }
}