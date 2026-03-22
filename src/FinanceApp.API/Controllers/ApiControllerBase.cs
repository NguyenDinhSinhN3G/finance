using FinanceApp.Application.Common;
using Microsoft.AspNetCore.Mvc;

namespace FinanceApp.API.Controllers;

public abstract class ApiControllerBase : ControllerBase
{
    protected IActionResult FromResult<T>(ServiceResult<T> result)
    {
        if (result.IsSuccess)
            return Ok(result.Value);

        var err = result.Error!;
        return err.Code switch
        {
            "NOT_FOUND" => NotFound(err),
            "FORBIDDEN" => StatusCode(StatusCodes.Status403Forbidden, err),
            "UNAUTHORIZED" => Unauthorized(err),
            "CONFLICT" => Conflict(err),
            _ => BadRequest(err)
        };
    }
}
