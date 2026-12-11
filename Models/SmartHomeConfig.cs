using System.Text.Json.Serialization;

namespace RHome.Models;

public sealed class SmartHomeConfig
{
    public string Title { get; set; } = "Smart Home";
    public string? StatusRequest { get; set; }
    public string? StatusResponsePath { get; set; } = "circuits";
    public List<RoomConfig> Rooms { get; set; } = [];
    public List<RequestTemplate> Requests { get; set; } = [];
}

public sealed class RoomConfig
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Icon { get; set; } = "?";
    public List<LightConfig> Lights { get; set; } = [];
}

public sealed class LightConfig
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Channel { get; set; } = string.Empty;
    public List<string> OnRequests { get; set; } = [];
    public bool IncludeInAllOff { get; set; } = true;
}

public sealed class RequestTemplate
{
    public string Id { get; set; } = string.Empty;
    public string Method { get; set; } = "POST";
    public string Url { get; set; } = string.Empty;
    public Dictionary<string, string> Headers { get; set; } = [];
    public string? Body { get; set; }
    public int DelayAfterMs { get; set; }
}

public enum CircuitState
{
    Unknown,
    Loading,
    Delivered,
    On,
    Off,
    Error
}

public sealed class CircuitViewState
{
    public CircuitState State { get; set; }
    public string? Message { get; set; }
}
