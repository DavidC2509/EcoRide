using Ardalis.Specification;
using Template.Domain.ExampleAggregate;
using Template.Services.Models;

namespace Template.Services.Query.ExampleQuery;

/// <summary>Proyección directa a SQL: sin tracking ni mapeo en memoria.</summary>
public sealed class ListExampleSpec : Specification<Example, ExampleModels>
{
    public ListExampleSpec()
    {
        Query.Select(x => new ExampleModels(x.Id, x.Name, x.Phone));
        Query.OrderBy(x => x.Name);
    }
}
