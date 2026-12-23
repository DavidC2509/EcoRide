using Core.Cqrs.Domain;
using Core.Cqrs.Domain.Domain;

namespace Template.Domain.ExampleAggregate;

public sealed class Example : BaseEntity, IAggregateRoot
{
    // Requerido por EF Core.
    private Example()
    {
        Name = string.Empty;
    }

    public Example(string name, string? phone)
    {
        Name = ValidateName(name);
        Phone = phone;
    }

    public string Name { get; private set; }

    public string? Phone { get; private set; }

    public void Update(string name, string? phone)
    {
        Name = ValidateName(name);
        Phone = phone;
    }

    private static string ValidateName(string name)
        => string.IsNullOrWhiteSpace(name)
            ? throw new ArgumentException("El nombre es obligatorio.", nameof(name))
            : name.Trim();
}
