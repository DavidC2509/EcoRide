using Core.Cqrs.CommandAndQueryHandler.Repository;
using Core.Cqrs.Domain;
using Core.Cqrs.Domain.Domain;
using Core.Cqrs.Domain.Repository;
using Template.Command.Database;

namespace Template.Command;

public sealed class EfRepository<T>(DataBaseContext context)
    : BaseRepository<T, DataBaseContext>(context), IRepository<T>
    where T : BaseEntity, IAggregateRoot;
