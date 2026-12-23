# EcoRide — Ecosistema de Microservicios con DDD, CQRS, gRPC Seguro, Persistencia Políglota, IA y .NET Aspire

Solución completa del reto práctico **EcoRide**, compuesta por dos microservicios altamente desacoplados orquestados mediante **.NET Aspire**.

## Estructura de la Solución (`EcoRide.sln`)

| Proyecto | Capa / Rol | Tecnologías Clave |
| :--- | :--- | :--- |
| `src/EcoRide.Domain` | Paso 1 — Dominio (DDD) | Agregado `Trip` (constructor `internal`), `TripFactory`, Value Object `Location`, `DomainException` |
| `tests/EcoRide.Domain.Tests` | Paso 1 — Pruebas Unitarias (TDD) | xUnit, `TripBuilder` |
| `src/EcoRide.Application` | Paso 2 — Aplicación (CQRS) | MediatR, Commands (`StartTripCommand`, `CompleteTripCommand`), Queries (`GetTripHistoryQuery` con **Dapper**) |
| `src/EcoRide.Infrastructure` | Paso 5 y 8 — Persistencia y Cliente gRPC | EF Core 10 (Fluent API + Owned Types `Location` + Migraciones SQL Server), Dapper `SqlConnectionFactory`, Cliente gRPC con `AuthMetadataInterceptor` |
| `src/EcoRide.Api` | Paso 3 y 8 — Microservicio A (Trip Service) | Minimal APIs (`/trips/start`, `/trips/{id}/complete`, `/trips/history`), Swagger/OpenAPI, Redis Cache, Cliente gRPC |
| `src/EcoRide.Contracts` | Paso 7 — Contrato Binario | `Protos/fleet.proto` (`FleetService`: `LockVehicle`, `ReportTelemetry`) |
| `src/EcoRide.FleetAnalytics` | Paso 6, 7, 8 y 9 — Microservicio B (Fleet Analytics) | MongoDB (Database-per-Microservice), Servidor gRPC con `AuthInterceptor`, **Microsoft Semantic Kernel** (`TelemetryDiagnosticPlugin`) |
| `src/EcoRide.ServiceDefaults` | Paso 10 — Observabilidad | OpenTelemetry (Traces, Metrics, Logs), Health Checks, Service Discovery |
| `src/EcoRide.AppHost` | Paso 4 y 10 — Orquestador Aspire | .NET Aspire `13.6.5`, SQL Server (puerto `1435`), Redis, MongoDB, Dashboard de Observabilidad |

## Ejecución y Validación (Paso 10)

### 1. Pruebas Unitarias (TDD)
```powershell
dotnet test EcoRide.sln
```

### 2. Levantar todo el ecosistema con .NET Aspire (requiere Docker Desktop activo)
```powershell
dotnet run --project src/EcoRide.AppHost/EcoRide.AppHost.csproj
```
Esto aprovisiona automáticamente los contenedores de **SQL Server (puerto 1435)**, **Redis**, **MongoDB**, ambos microservicios y abre el **Dashboard de .NET Aspire** con trazas distribuidas OpenTelemetry.

### 3. Probar el flujo completo (CQRS -> gRPC Seguro -> MongoDB -> IA Semantic Kernel)
Abre [src/EcoRide.Api/EcoRide.Api.http](src/EcoRide.Api/EcoRide.Api.http) en Visual Studio o VS Code (REST Client) y ejecuta las peticiones en orden (o utiliza Swagger UI).

### 4. Documentación Detallada y Reflexión Personal
- Explicación proyecto por proyecto: [DOCUMENTACION_PROYECTOS.md](DOCUMENTACION_PROYECTOS.md)
- Reflexión personal: [REFLEXION.md](REFLEXION.md)
