namespace s0mqtt.DTO;

public class PinState
{

    public int Pin { get; set; }
    public double WhPerPulse { get; set; }     
    public long PulseCount { get; set; }
    public DateTime LastPulse { get; set; } = DateTime.MinValue;
    public double CurrentPowerW { get; set; }
    public PinConfig PinConfig { get; set; }
    public double EnergyKWh => PulseCount / (double)PinConfig.PulsesPerKWh;
    public double PowerKW => CurrentPowerW / 1000.0;
}
