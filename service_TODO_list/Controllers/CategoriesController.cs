using Microsoft.AspNetCore.Mvc;
using service_TODO_list.Contracts;
using service_TODO_list.Contracts.CategoryDTOs;
using service_TODO_list.Contracts.Responses;
using service_TODO_list.Contracts.UserDTOs;
using service_TODO_list.Exceptions;
using service_TODO_list.Services;

namespace service_TODO_list.Controllers;

[ApiController]
[Route("categories")]
public sealed class CategoriesController(CategoryService categoryService) : ControllerBase
{
    [HttpGet("{id:long}")]
    [ProducesResponseType<CategoryDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(
        [FromRoute] long id, 
        CancellationToken cancellationToken)
    {
        var categoryDto = await categoryService.GetCategory(id, cancellationToken);

        if (categoryDto != null)
        {
            return Ok(categoryDto);
        }
        
        var error = new ApiErrorResponse(
            Status: StatusCodes.Status404NotFound,
            Error: "Not Found",
            Message: "Category not found");
            
        return NotFound(error);
    }
    
    [HttpPost]
    [ProducesResponseType<CategoryDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status415UnsupportedMediaType)]
    public async Task<IActionResult> Add(
        [FromBody] CategoryInput categoryInput, 
        CancellationToken cancellationToken)
    {
        var categoryDto = await categoryService.AddCategory(categoryInput, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, categoryDto);
    }

    [HttpGet]
    [ProducesResponseType<CategoryPage>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetCategories(
        [FromQuery] long? userId, 
        [FromQuery] string? q,
        [FromQuery] int page = 0,
        [FromQuery] int size = 20,
        [FromQuery] string sort = "id,asc",
        CancellationToken cancellationToken = default)
    {
        var categoryPage = await categoryService.GetCategories(
            page: page,
            size: size,
            sort: sort,
            userId: userId,
            q: q,
            cancellationToken: cancellationToken);
        
        return Ok(categoryPage);
    }
    
    [HttpPut("{id:long}")]
    [ProducesResponseType<CategoryDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status415UnsupportedMediaType)]
    public async Task<IActionResult> Put(
        [FromRoute] long id,
        [FromBody] CategoryName categoryName, 
        CancellationToken cancellationToken)
    {
        var categoryDto = await categoryService.PutCategory(id, categoryName, cancellationToken);
        
        if (categoryDto != null)
        {
            return Ok(categoryDto);
        }
        
        var error = new ApiErrorResponse(
            Status: StatusCodes.Status404NotFound,
            Error: "Not Found",
            Message: "Category not found");
            
        return NotFound(error);
    }
    
    [HttpDelete("{id:long}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RemoveById(
        [FromRoute] long id, 
        CancellationToken cancellationToken)
    {
        var categoryDto = await categoryService.RemoveCategory(id, cancellationToken);

        if (categoryDto != null)
        {
            return NoContent();
        }
        
        var error = new ApiErrorResponse(
            Status: StatusCodes.Status404NotFound,
            Error: "Not Found",
            Message: "Category not found");
            
        return NotFound(error);
    }
}