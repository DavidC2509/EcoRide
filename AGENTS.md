---
description: Reglas y arquitectura del repositorio Template (.NET 10, CQRS, DDD, EF Core, Core.Cqrs.*).
---

# Reglas del Proyecto `Template`

Este repositorio es la plantilla base .NET 10 (`Template.sln`) para microservicios/APIs basados en Clean Architecture, DDD, CQRS y los paquetes NuGet `Core.Cqrs.*`.

## Estructura de la Solución

- `src/Template/Domain` (`Template.Domain`): Entidades, Agregados (`IAggregateRoot`), Specifications y contratos de dominio. Tiene `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>`.
- `src/Template/Command` (`Template.Command`): Infraestructura de persistencia (`DataBaseContext`, `EfRepository<T>`, `StartupSetup`, `DefaultInfrastructureModule`, `Migrations/`).
- `src/Template/Services` (`Template.Services`): Capa de aplicación (Commands, Queries, Handlers, DTOs/Models, `DependencyInjection.cs`).
- `src/Template/Api` (`Template.Api`): Punto de entrada HTTP (`Program.cs`, `Controllers/`, `Endpoints/`, `Extensions/`).

## Reglas Específicas de este Repositorio

1. **Pureza de `Domain`**: No agregar paquetes de infraestructura, BD, ASP.NET Core ni Identity en `Domain.csproj`. Mantener solo `Core.Cqrs.Domain` y lógica pura de dominio.
2. **Persistencia (`DataBaseContext`)**:
   - Usar `Owner = "template"` y `TablePrefix = "template"` (al clonar la plantilla para un nuevo servicio, reemplazarlos por el dominio correspondiente).
   - Registrar configuraciones con `IEntityTypeConfiguration<T>` en `Command/Database/Configurations/` y aplicarlas con `ApplyConfigurationsFromAssembly(typeof(DataBaseContext).Assembly)` sin llamar recursivamente a `OnModelCreating`.
3. **DI y MediatR**:
   - DI nativo (`Microsoft.Extensions.DependencyInjection`); Autofac fue eliminado. Los repositorios se registran en `Command/StartupSetup.AddInfrastructure(...)` y MediatR en `Services/DependencyInjection.AddApplication()`. No duplicar registros.
4. **Pipeline HTTP (`Api/Program.cs`)**:
   - Orden: `UseExceptionHandler` -> Swagger (solo Development) -> `UseHttpsRedirection` -> `UseRouting` -> `UseAuthentication` -> `UseAuthorization` -> `MapControllers()` / `MapTemplate()`. Errores vía `AddCqrsExceptionHandling()` (ProblemDetails RFC 9457).
5. **Consistencia de Tipos y Mapeos**:
   - `BaseEntity` usa `Guid Id`; `BaseEntityNumber` usa `int Id`. Los DTOs son `sealed record` y se obtienen con proyección en una `Specification<T, TResult>` (sin AutoMapper).
   - Propagar siempre `CancellationToken` en Handlers y llamadas a `_repository`.
6. **NuGets `Core.Cqrs.*` (1.0.4)**:
   - Fuentes locales en `D:\Proyectos\GithubDavid\templatev2\Nuget`; feed local `Nuget\.local-feed` configurado en `..\nuget.config`. Para cambiarlos usar la skill `core-cqrs-nugets-maintainer`.
7. **Skills versionadas**: `.agents/skills/` contiene copia de las skills globales para compartirlas vía GitHub.

## Comandos Frecuentes

- Compilar solución: `dotnet build Template.sln`
- Agregar migración EF Core: `dotnet ef migrations add <Nombre> --project src/Template/Command --startup-project src/Template/Api`
- Ejecutar API: `dotnet run --project src/Template/Api`
