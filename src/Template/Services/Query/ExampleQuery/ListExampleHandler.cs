using Core.Cqrs.CommandAndQueryHandler;
using Core.Cqrs.Domain.Repository;
using Template.Domain.ExampleAggregate;
using Template.Services.Models;

namespace Template.Services.Query.ExampleQuery;

public sealed class ListExampleHandler(IReadRepository<Example> repository)
    : BaseQueryHandler<Example, ListExampleQuery, IEnumerable<ExampleModels>>(repository)
{
    public override async Task<IEnumerable<ExampleModels>> Handle(
        ListExampleQuery request, CancellationToken cancellationToken)
        => await _repository.ListAsync(new ListExampleSpec(), cancellationToken);
}
