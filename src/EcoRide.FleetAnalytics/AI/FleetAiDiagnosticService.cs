using System.Text.Json;
using EcoRide.FleetAnalytics.Models;
using EcoRide.FleetAnalytics.Persistence;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;

namespace EcoRide.FleetAnalytics.AI;

public interface IFleetAiDiagnosticService
{
    Task<string> GeneratePredictiveDiagnosisAsync(string scooterId, CancellationToken cancellationToken = default);
}

/// <summary>
/// Orchestrates Semantic Kernel to transform raw MongoDB IoT telemetry JSON
/// into natural-language predictive maintenance reports using an LLM (OpenAI / local)
/// with a deterministic Semantic Kernel plugin fallback when no external API key is configured.
/// </summary>
public sealed class FleetAiDiagnosticService : IFleetAiDiagnosticService
{
    private readonly IMongoTelemetryRepository _telemetryRepository;
    private readonly Kernel _kernel;
    private readonly ILogger<FleetAiDiagnosticService> _logger;

    public FleetAiDiagnosticService(
        IMongoTelemetryRepository telemetryRepository,
        Kernel kernel,
        ILogger<FleetAiDiagnosticService> logger)
    {
        _telemetryRepository = telemetryRepository;
        _kernel = kernel;
        _logger = logger;
    }

    public async Task<string> GeneratePredictiveDiagnosisAsync(
        string scooterId,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<ScooterTelemetryDocument> history = await _telemetryRepository
            .GetTelemetryHistoryAsync(scooterId, limit: 50, cancellationToken);

        string telemetryJson = JsonSerializer.Serialize(history);

        IChatCompletionService? chatService = _kernel.Services.GetService<IChatCompletionService>();
        if (chatService is not null)
        {
            try
            {
                string prompt = $"""
                    Eres un ingeniero experto en mantenimiento predictivo de flotas de patinetes eléctricos EcoRide.
                    Analiza el siguiente historial JSON de telemetría de MongoDB para el scooter '{scooterId}' y genera un reporte en español con este formato exacto:

                    [REPORTE DE IA - SISTEMA DE ALERTA ECO-RIDE]
                    Análisis de Telemetría para Scooter ID: {scooterId}
                    Diagnóstico: <resumen técnico de caídas de voltaje y eventos de acelerómetro G-Force>
                    Recomendación Predictiva: <acción operativa clara para técnicos>

                    Telemetría JSON:
                    {telemetryJson}
                    """;

                FunctionResult llmResult = await _kernel.InvokePromptAsync(prompt, cancellationToken: cancellationToken);
                string report = llmResult.GetValue<string>() ?? string.Empty;
                if (!string.IsNullOrWhiteSpace(report))
                {
                    return report.Trim();
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "External LLM call via Semantic Kernel failed. Falling back to local Semantic Kernel TelemetryDiagnosticPlugin.");
            }
        }

        // Invoke the registered Semantic Kernel plugin function locally
        KernelArguments args = new()
        {
            ["scooterId"] = scooterId,
            ["telemetryJson"] = telemetryJson
        };

        FunctionResult pluginResult = await _kernel.InvokeAsync(
            pluginName: "TelemetryDiagnostics",
            functionName: "analyze_telemetry_json",
            arguments: args,
            cancellationToken: cancellationToken);

        return pluginResult.GetValue<string>() ?? "[REPORTE DE IA - SISTEMA DE ALERTA ECO-RIDE] Sin datos disponibles.";
    }
}
