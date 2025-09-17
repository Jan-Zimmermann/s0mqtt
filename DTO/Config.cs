namespace s0mqtt.DTO;

public class Config
{
    public List<PinConfig> PinConfigs { get; set; }


    public string EnergyStorageFile { get; set; }

    public MqttConfig MqttConfig { get; set; }

}