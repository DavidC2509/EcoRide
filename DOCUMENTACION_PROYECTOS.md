# Documentación Detallada por Proyecto — Ecosistema EcoRide

Este documento explica el propósito, la arquitectura, las dependencias y los componentes principales de cada uno de los proyectos que conforman la solución `EcoRide.sln`.

---

## Mapa General de Dependencias

```mermaid
flowchart TD
    AppHost["EcoRide.AppHost<br/>(.NET Aspire 13.6.5)"]
    ServiceDefaults["EcoRide.ServiceDefaults<br/>(OpenTelemetry + HealthChecks)"]

    Api["EcoRide.Api<br/>(Microservicio A - Minimal APIs)"]
    App["EcoRide.Application<br/>(CQRS: Commands + Queries Dapper)"]
    Infra["EcoRide.Infrastructure<br/>(EF Core + Dapper + Cliente gRPC)"]
    Domain["EcoRide.Domain<br/>(DDD: Trip, Location, TripFactory)"]
    Tests["EcoRide.Domain.Tests<br/>(TDD con xUnit + TripBuilder)"]

    Contracts["EcoRide.Contracts<br/>(fleet.proto)"]
    Fleet["EcoRide.FleetAnalytics<br/>(Microservicio B - MongoDB + Servidor gRPC + Semantic Kernel IA)"]

    AppHost --> Api
    AppHost --> Fleet
    Api --> ServiceDefaults
    Api --> App
    Api --> Infra
    App --> Domain
    Infra --> App
    Infra --> Domain
    Infra -.->|Cliente gRPC| Contracts
    Tests --> Domain
    Fleet --> ServiceDefaults
    Fleet -.->|Servidor gRPC| Contracts
    Api <==>|gRPC Seguro HTTP/2 + x-api-key| Fleet
```

---

## 1. `src/EcoRide.Domain` — Núcleo del Dominio (DDD)

- **Rol arquitectónico:** Capa más interna de la arquitectura Onion (*Core*). **No tiene dependencias externas** (cero NuGet de bases de datos, web o frameworks), lo que garantiza que las reglas de negocio sean 100% puras, portables y deterministas.
- **Paso del reto:** Paso 1 (Diseño del Dominio y Agregados).
- **Componentes principales:**
  - `Entities/Trip.cs`: Raíz del agregado (*Aggregate Root*) que encapsula el ciclo de vida de un viaje (`Created` → `Active` → `Completed` / `Cancelled`). Su constructor es `internal` para impedir que capas externas creen viajes inválidos, obligando a pasar siempre por `TripFactory`. Expone métodos de negocio como `Start()`, `Complete()`, `Cancel()` y `HasCriticalBatteryAlert()` (`< 15%`), calculando distancia y tarifa total internamente.
  - `ValueObjects/Location.cs`: Objeto de valor inmutable (`record`) que valida rangos geográficos (latitud `-90..90`, longitud `-180..180`) y calcula distancias mediante la fórmula de Haversine (`DistanceToKm`).
  - `Factories/TripFactory.cs`: Factoría estática (`Create` y `CreateAndStart`) que centraliza la instanciación válida de `Trip`.
  - `Enums/TripStatus.cs`: Estados válidos del viaje.
  - `Exceptions/DomainException.cs`: Excepción tipada para violaciones de invariantes de negocio.
  - `Repositories/ITripRepository.cs`: Contrato (puerto) de persistencia que implementará `EcoRide.Infrastructure`.

---

## 2. `tests/EcoRide.Domain.Tests` — Pruebas Unitarias (TDD)

- **Rol arquitectónico:** Suite de verificación automatizada del núcleo de dominio.
- **Paso del reto:** Paso 1 (Metodología TDD con xUnit).
- **Dependencias clave:** `xUnit`, `Microsoft.NET.Test.Sdk`, referencia a `EcoRide.Domain`.
- **Componentes principales:**
  - `Builders/TripBuilder.cs`: Implementación del patrón *Test Data Builder* para construir instancias de `Trip` de forma fluida y determinista mediante `TripFactory`.
  - `TripTests.cs`: Valida que `Trip` no tenga constructores públicos (mediante reflexión), transiciones de estado (`Start`, `Complete`, `Cancel`), cálculo de costo, detección de batería crítica (`< 15%`) y rechazo de invariantes inválidas (batería inicial insuficiente, fechas invertidas, doble inicio).
  - `LocationTests.cs`: Valida creación de coordenadas, rangos fuera de límite, igualdad por valor y cálculo de distancia.

---

## 3. `src/EcoRide.Application` — Capa de Aplicación (CQRS)

- **Rol arquitectónico:** Orquesta los casos de uso separando físicamente el camino de **escritura (Commands)** del camino de **lectura (Queries)** mediante **MediatR**.
- **Paso del reto:** Paso 2 (Separación de Responsabilidades CQRS).
- **Dependencias clave:** `MediatR`, `Dapper`, referencia a `EcoRide.Domain`.
- **Componentes principales:**
  - `Commands/StartTrip/`: `StartTripCommand` y `StartTripCommandHandler` crean e inician el agregado `Trip` vía `TripFactory` y lo persisten usando `ITripRepository` (EF Core).
  - `Commands/CompleteTrip/`: `CompleteTripCommand` y `CompleteTripCommandHandler` finalizan el viaje en SQL Server y, si `trip.HasCriticalBatteryAlert()` es verdadero (`< 15%`), disparan de forma síncrona el bloqueo remoto del vehículo vía `IFleetGrpcClient`.
  - `Queries/GetTripHistory/`: `GetTripHistoryQuery`, `TripHistoryDto` y `GetTripHistoryQueryHandler`. **Omite EF Core** y ejecuta una consulta SQL plana directa con **Dapper** sobre `ISqlConnectionFactory` para maximizar la velocidad de lectura.
  - `Abstractions/`: Define los puertos `ISqlConnectionFactory` (para Dapper) e `IFleetGrpcClient` (para comunicación gRPC desacoplada).
  - `DependencyInjection.cs`: Registra los manejadores de MediatR (`AddEcoRideApplication()`).

---

## 4. `src/EcoRide.Infrastructure` — Persistencia Relacional y Cliente gRPC

- **Rol arquitectónico:** Implementa los adaptadores técnicos de acceso a datos relacionales (SQL Server) y comunicación externa (cliente gRPC).
- **Paso del reto:** Paso 5 (EF Core + Migraciones) y Paso 8 (Cliente gRPC).
- **Dependencias clave:** `Microsoft.EntityFrameworkCore.SqlServer`, `Microsoft.Data.SqlClient`, `Grpc.Net.ClientFactory`, `Grpc.Tools`, `Google.Protobuf`.
- **Componentes principales:**
  - `Persistence/EcoRideDbContext.cs`: Contexto de EF Core con `DbSet<Trip>`.
  - `Persistence/Configurations/TripConfiguration.cs`: Configuración *Fluent API* que mapea los Value Objects `StartLocation` y `EndLocation` como tipos incrustados (*Owned Types*: `StartLatitude`, `StartLongitude`, `EndLatitude`, `EndLongitude`) e índices de consulta.
  - `Persistence/Migrations/`: Migración *Code-First* (`InitialCreate`) generada con `dotnet ef migrations add`.
  - `Persistence/DesignTimeDbContextFactory.cs`: Permite ejecutar comandos `dotnet ef` en tiempo de diseño sin depender del host en ejecución.
  - `Persistence/TripRepository.cs`: Implementación de `ITripRepository` con EF Core.
  - `Persistence/SqlConnectionFactory.cs`: Fábrica de `SqlConnection` usada por los queries de Dapper.
  - `Grpc/AuthMetadataInterceptor.cs`: Interceptor cliente que inyecta automáticamente el token de seguridad (`x-api-key`) en las cabeceras HTTP/2 Metadata de cada llamada gRPC.
  - `Grpc/FleetGrpcClientAdapter.cs`: Adaptador que implementa `IFleetGrpcClient` usando el cliente tipado autogenerado desde `fleet.proto`.

---

## 5. `src/EcoRide.Api` — Microservicio A (Trip Service / Minimal APIs)

- **Rol arquitectónico:** Capa de presentación HTTP REST ligera del microservicio de viajes.
- **Paso del reto:** Paso 3 (Minimal APIs + OpenAPI) y Paso 8 (Consumo gRPC al finalizar viaje).
- **Dependencias clave:** `Swashbuckle.AspNetCore`, `Microsoft.Extensions.Caching.StackExchangeRedis`, `EcoRide.Application`, `EcoRide.Infrastructure`, `EcoRide.ServiceDefaults`.
- **Componentes principales:**
  - `Endpoints/TripEndpoints.cs`: Define las Minimal APIs bajo `/trips`:
    - `POST /trips/start`: Inicia un viaje (CQRS Command) y cachea el estado activo en Redis.
    - `POST /trips/{id}/complete`: Finaliza el viaje, limpia caché en Redis y, si la batería es `< 15%`, invoca al microservicio de analítica por gRPC seguro devolviendo el estado del bloqueo y el reporte de IA.
    - `GET /trips/history`: Consulta el historial de viajes ultrarrápido mediante Dapper.
  - `Program.cs`: Configura `AddServiceDefaults()` (OpenTelemetry), capas Onion, Redis, Swagger/OpenAPI y aplica automáticamente las migraciones de EF Core en `Development`.
  - `EcoRide.Api.http`: Archivo de pruebas HTTP listo para ejecutar el flujo completo end-to-end.

---

## 6. `src/EcoRide.Contracts` — Contratos Binarios gRPC

- **Rol arquitectónico:** Define el contrato compartido de comunicación binaria fuertemente tipada entre microservicios.
- **Paso del reto:** Paso 7 (Definición de contratos `.proto`).
- **Componentes principales:**
  - `Protos/fleet.proto`: Define el servicio `FleetService` con dos RPCs:
    - `LockVehicle(LockVehicleRequest) returns (LockVehicleResponse)`: Bloquea de inmediato un scooter en MongoDB y devuelve el diagnóstico predictivo de IA.
    - `ReportTelemetry(TelemetryRequest) returns (TelemetryResponse)`: Registra eventos de telemetría IoT.
  - Compilado como `Client` en `EcoRide.Infrastructure` y como `Server` en `EcoRide.FleetAnalytics`.

---

## 7. `src/EcoRide.FleetAnalytics` — Microservicio B (Telemetría NoSQL, Servidor gRPC e IA)

- **Rol arquitectónico:** Microservicio autónomo dedicado a ingesta de telemetría IoT pesada, bloqueo de flota y mantenimiento predictivo con IA (*Database-per-Microservice*).
- **Paso del reto:** Paso 6 (MongoDB), Paso 7 y 8 (Servidor gRPC Seguro) y Paso 9 (Inteligencia Artificial con Semantic Kernel).
- **Dependencias clave:** `MongoDB.Driver`, `Grpc.AspNetCore`, `Microsoft.SemanticKernel`, `Swashbuckle.AspNetCore`, `EcoRide.ServiceDefaults`.
- **Componentes principales:**
  - `Models/ScooterTelemetryDocument.cs`: Documentos BSON para telemetría (`scooter_telemetry`: batería, voltaje, fuerza G del acelerómetro, coordenadas) y estado de bloqueo (`scooter_status`).
  - `Persistence/MongoTelemetryRepository.cs`: Repositorio documental en MongoDB para guardar telemetría, consultar historial y bloquear vehículos (`LockVehicleAsync`).
  - `Grpc/AuthInterceptor.cs`: Interceptor servidor que audita cada llamada gRPC, valida el header `x-api-key` y rechaza con `Unauthenticated` si falta o es inválido.
  - `Grpc/FleetGrpcService.cs`: Implementación del servidor `FleetService.FleetServiceBase`; al recibir `LockVehicle`, guarda la instantánea crítica en MongoDB, invoca el servicio de IA de Semantic Kernel y bloquea el scooter.
  - `AI/TelemetryDiagnosticPlugin.cs`: Plugin cognitivo de **Microsoft Semantic Kernel** (`[KernelFunction("analyze_telemetry_json")]`) que analiza caídas súbitas de voltaje y colisiones (`G-Force > 2.1`) sobre el JSON de telemetría.
  - `AI/FleetAiDiagnosticService.cs`: Orquesta Semantic Kernel usando un LLM externo (OpenAI o endpoint local compatible si se configura `AI:OpenAI:ApiKey`) con respaldo automático al plugin local para generar siempre el reporte `[REPORTE DE IA - SISTEMA DE ALERTA ECO-RIDE]`.
  - `Program.cs`: Configura MongoDB, Semantic Kernel, servidor gRPC con `AuthInterceptor`, Swagger y endpoints Minimal API (`/telemetry`, `/telemetry/{scooterId}`, `/telemetry/{scooterId}/diagnose`, `/vehicles/{scooterId}/status`).

---

## 8. `src/EcoRide.ServiceDefaults` — Observabilidad y Resiliencia Compartida

- **Rol arquitectónico:** Proyecto compartido estándar de .NET Aspire referenciado por todos los microservicios.
- **Paso del reto:** Paso 10 (Observabilidad con OpenTelemetry).
- **Dependencias clave:** `OpenTelemetry.*` (OTLP Exporter, AspNetCore, Http, GrpcNetClient, Runtime), `Microsoft.Extensions.ServiceDiscovery`, `Microsoft.Extensions.Http.Resilience`.
- **Componentes principales:**
  - `Extensions.cs`: Provee `AddServiceDefaults()` (configura trazas distribuidas HTTP + gRPC, métricas, logs estructurados, *Service Discovery* y políticas de resiliencia) y `MapDefaultEndpoints()` (`/health` y `/alive`).

---

## 9. `src/EcoRide.AppHost` — Orquestador .NET Aspire

- **Rol arquitectónico:** Infraestructura como Código (IaC) en C# fuertemente tipado que levanta y conecta contenedores locales, secretos y microservicios junto con el Dashboard de Observabilidad.
- **Paso del reto:** Paso 4 (Orquestación con Aspire) y Paso 10 (Dashboard de Observabilidad).
- **Dependencias clave:** SDK `Aspire.AppHost.Sdk/13.6.5` y paquetes unificados `Aspire.Hosting.SqlServer`, `Aspire.Hosting.Redis` y `Aspire.Hosting.MongoDB` en versión `13.6.5`.
- **Componentes principales:**
  - `AppHost.cs`: Declara SQL Server (puerto host `1435`, BD `ecoridedb`), Redis (`redis`), MongoDB (`fleetanalyticsdb`), el secreto `grpc-api-token` compartido y enlaza `EcoRide.FleetAnalytics` y `EcoRide.Api` con `WithReference(...)` y `WaitFor(...)`.
