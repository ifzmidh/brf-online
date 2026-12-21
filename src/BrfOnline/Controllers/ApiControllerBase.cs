using BrfOnline.Auth;
using BrfOnline.Models;
using Microsoft.AspNetCore.Mvc;

namespace BrfOnline.Controllers;

[ApiController]
public abstract class ApiControllerBase : ControllerBase
{
    protected MockUser CurrentActor => MockUsers.FromPrincipal(User);

    protected IActionResult ToActionResult<T>(ApiResult<T> result)
    {
        if (result.IsSuccess)
        {
            return result.StatusCode == 201
                ? StatusCode(StatusCodes.Status201Created, result.Data)
                : Ok(result.Data);
        }

        return StatusCode(result.StatusCode, new
        {
            status = result.StatusCode,
            message = result.ErrorMessage,
            errors = result.ValidationErrors.Count > 0 ? result.ValidationErrors : null
        });
    }
}
