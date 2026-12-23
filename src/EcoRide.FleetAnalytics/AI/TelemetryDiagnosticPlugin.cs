using System.ComponentModel;
using System.Text;
using System.Text.Json;
using EcoRide.FleetAnalytics.Models;
using Microsoft.SemanticKernel;

namespace EcoRide.FleetAnalytics.AI;

/// <summary>
/// Semantic Kernel cognitive plugin that inspects JSON scooter telemetry (voltage drops,
/// battery depletion rate, accelerometer G-force spikes) and generates a structured
/// predictive maintenance assessment.
/// </summary>
public sealed class TelemetryDiagnosticPlugin
{
    [KernelFunction("analyze_telemetry_json")]
    [Description("Analyzes a scooter's JSON telemetry history for sudden voltage drops and accelerometer impacts.")]
    public string AnalyzeTelemetryJson(
        [Description("Scooter identifier")] string scooterId,
        [Description("Serialized JSON array of telemetry readings")] string telemetryJson)
    {
        List<ScooterTelemetryDocument> readings = JsonSerializer.Deserialize<List<ScooterTelemetryDocument>>(
            telemetryJson,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? [];

        if (readings.Count == 0)
        {
            return $"""
                [REPORTE DE IA - SISTEMA DE ALERTA ECO-RIDE]
                Análisis de Telemetría para Scooter ID: {scooterId}
                Diagnóstico: No se encontraron lecturas previas de telemetría en MongoDB; bloqueo preventivo activado por alerta crítica de batería.
                Recomendación Predictiva: Realizar inspección estándar de batería y sensores IoT antes de reincorporar el vehículo a la flota.
                """;
        }

        List<ScooterTelemetryDocument> ordered = readings.OrderBy(r => r.TimestampUtc).ToList();
        ScooterTelemetryDocument first = ordered.First();
        ScooterTelemetryDocument last = ordered.Last();

        double batteryDrop = Math.Max(0, first.BatteryLevel - last.BatteryLevel);
        double elapsedMinutes = Math.Max(1.0, (last.TimestampUtc - first.TimestampUtc).TotalMinutes);
        List<ScooterTelemetryDocument> collisionEvents = ordered.Where(r => r.GForce > 2.1).ToList();
        double minVoltage = ordered.Min(r => r.Voltage);

        StringBuilder sb = new();
        sb.AppendLine("[REPORTE DE IA - SISTEMA DE ALERTA ECO-RIDE]");
        sb.AppendLine($"Análisis de Telemetría para Scooter ID: {scooterId}");

        if (collisionEvents.Count > 0 || batteryDrop >= 15.0)
        {
            string impactDetails = collisionEvents.Count > 0
                ? $" junto con {collisionEvents.Count} evento(s) de colisión registrados en el acelerómetro (G-Force > 2.1, pico {collisionEvents.Max(c => c.GForce):F2}G) a las {collisionEvents.Last().TimestampUtc:HH:mm:ss} UTC"
                : string.Empty;

            sb.AppendLine(
                $"Diagnóstico: Se detectó una caída súbita de voltaje (del {first.BatteryLevel:F0}% al {last.BatteryLevel:F0}% en {elapsedMinutes:F0} minutos de viaje activo; voltaje mínimo {minVoltage:F1}V){impactDetails}.");
            sb.AppendLine(
                "Recomendación Predictiva: No reabastecer batería ordinariamente. Se sugiere envío inmediato al taller técnico. Hay una alta probabilidad de cortocircuito o daño en la celda de protección física de la batería de litio por impacto físico externo.");
        }
        else
        {
            sb.AppendLine(
                $"Diagnóstico: Descarga progresiva detectada (batería actual {last.BatteryLevel:F0}%, voltaje mínimo {minVoltage:F1}V) sin eventos críticos de impacto en acelerómetro.");
            sb.AppendLine(
                "Recomendación Predictiva: Bloqueo preventivo correcto. Programar recarga controlada en estación base y verificar ciclos de carga de la batería.");
        }

        return sb.ToString().TrimEnd();
    }
}
