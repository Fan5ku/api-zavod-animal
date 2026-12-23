using Microsoft.AspNetCore.Mvc;
using Zavod.Api.Services;

namespace Zavod.Api.Controllers;

[ApiController]
public abstract class ApiControllerBase : ControllerBase
{
    protected ActionResult ToActionResult<T>(ServiceResult<T> result) => result.Status switch
    {
        ServiceStatus.Ok => Ok(result.Data),
        ServiceStatus.Created => StatusCode(StatusCodes.Status201Created, result.Data),
        ServiceStatus.NoContent => NoContent(),
        ServiceStatus.BadRequest => BadRequest(new { message = result.Error }),
        ServiceStatus.Unauthorized => Unauthorized(new { message = result.Error }),
        ServiceStatus.Forbidden => StatusCode(StatusCodes.Status403Forbidden, new { message = result.Error }),
        ServiceStatus.NotFound => NotFound(new { message = result.Error }),
        ServiceStatus.Conflict => Conflict(new { message = result.Error }),
        _ => StatusCode(StatusCodes.Status500InternalServerError)
    };
}