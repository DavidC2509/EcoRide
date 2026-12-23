using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace EcoRide.FleetAnalytics.Models;

public sealed class ScooterTelemetryDocument
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    [BsonElement("scooterId")]
    public string ScooterId { get; set; } = string.Empty;

    [BsonElement("batteryLevel")]
    public double BatteryLevel { get; set; }

    [BsonElement("voltage")]
    public double Voltage { get; set; }

    [BsonElement("gForce")]
    public double GForce { get; set; }

    [BsonElement("latitude")]
    public double Latitude { get; set; }

    [BsonElement("longitude")]
    public double Longitude { get; set; }

    [BsonElement("timestampUtc")]
    public DateTime TimestampUtc { get; set; } = DateTime.UtcNow;

    [BsonElement("notes")]
    public string? Notes { get; set; }
}

public sealed class ScooterStatusDocument
{
    [BsonId]
    public string ScooterId { get; set; } = string.Empty;

    [BsonElement("isLocked")]
    public bool IsLocked { get; set; }

    [BsonElement("lockReason")]
    public string? LockReason { get; set; }

    [BsonElement("lastBatteryLevel")]
    public double LastBatteryLevel { get; set; }

    [BsonElement("lastLatitude")]
    public double LastLatitude { get; set; }

    [BsonElement("lastLongitude")]
    public double LastLongitude { get; set; }

    [BsonElement("updatedAtUtc")]
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    [BsonElement("lastAiReport")]
    public string? LastAiReport { get; set; }
}
