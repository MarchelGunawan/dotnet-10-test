using Microsoft.AspNetCore.Mvc;
using MediatR;

namespace TodoApi.WebApi.Areas.V1.Controllers;

[Route(ApiVersioning.V1.BaseRoute)]
[ApiVersion(ApiVersioning.V1.Number)]
[ProducesResponseType(StatusCodes.Status400BadRequest)]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
[ProducesResponseType(StatusCodes.Status500InternalServerError)]
public class ApiControllerBase : ControllerBase
{
    private ISender _mediator = default!;

    protected ApiControllerBase(ISender mediator)
    {
        _mediator = mediator;
    }

    protected ISender Mediator => _mediator ??= HttpContext.RequestServices.GetRequiredService<ISender>();
}
