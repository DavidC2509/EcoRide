using ControllerCqrs;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Template.Services.Models;
using Template.Services.Query.ExampleQuery;

namespace Template.Api.Controllers;

[Produces("application/json")]
[Route("api/example")]
[ApiController]
public sealed class ExampleController(IMediator mediator) : ServiceBaseController(mediator)
{
    /// <summary>Listado de ejemplos.</summary>
    [HttpGet("list")]
    public Task<ActionResult<IEnumerable<ExampleModels>>> List(CancellationToken cancellationToken)
        => SendRequest(new ListExampleQuery(), cancellationToken);
}
