using Core.Cqrs.CommandAndQueryHandler;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Template.Domain.ExampleAggregate;

namespace Template.Command.Database;

public sealed class DataBaseContext : BaseDbContext
{
    public DataBaseContext(DbContextOptions<DataBaseContext> options, IMediator mediator)
        : base(options, mediator)
    {
    }

    public override string Owner => "template";

    public override string TablePrefix => "template";

    public DbSet<Example> Examples => Set<Example>();

    /// <summary>
    /// Las <c>IEntityTypeConfiguration&lt;T&gt;</c> se aplican automáticamente desde BaseDbContext.
    /// No llamar a OnModelCreating aquí (recursión).
    /// </summary>
    protected override void OnPreModelCreating(ModelBuilder modelBuilder)
    {
    }
}
