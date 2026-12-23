using MediatR;
using Template.Services.Models;

namespace Template.Services.Query.ExampleQuery;

public sealed record ListExampleQuery : IRequest<IEnumerable<ExampleModels>>;
