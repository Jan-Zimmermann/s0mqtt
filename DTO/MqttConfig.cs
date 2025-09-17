namespace s0mqtt.DTO;

public class MqttConfig
{
    public string Broker { get; set; }

    public int Port { get; set; }

    public string TopicBase { get; set; }

    public int PublishIntervalMs { get; set; }

    public string Username { get; set; }

    public string Password { get; set; }

    public string ClientId { get; set; } = "s0mqtt";
}