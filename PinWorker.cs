using System.Device.Gpio;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using MQTTnet;
using s0mqtt.DTO;

namespace s0mqtt;

public class PinWorker
{
    private readonly ILogger<PinWorker> _logger;
    private readonly Config _config;
    private readonly GpioController _gpio;
    private readonly IMqttClient _mqttClient;
    private readonly Dictionary<int, PinState> _pins = new();

    public PinWorker(ILogger<PinWorker> logger, Config config, IMqttClient mqttClient)
    {
        _logger = logger;
        _config = config;
        _mqttClient = mqttClient;
        _gpio = new GpioController();

        InitPins();
    }

    private void InitPins()
    {
        foreach (var pc in _config.PinConfigs)
        {
            var state = new PinState
            {
                Pin = pc.Pin,
                WhPerPulse = 1000 / pc.PulsesPerKWh,
                PinConfig = pc                
            };

            _pins[pc.Pin] = state;
            _gpio.OpenPin(pc.Pin, PinMode.InputPullDown);

            _gpio.RegisterCallbackForPinValueChangedEvent(
                pc.Pin, PinEventTypes.Rising, (s, e) => OnPulse(pc.Pin));

            _logger.LogInformation("GPIO: {pin}, Name: {Name} überwacht mit {ppk} Imp./kWh.", pc.Pin, pc.Name, pc.PulsesPerKWh);
        }
    }

    private void OnPulse(int pin)
    {
        var state = _pins[pin];
        state.PulseCount++;

        var now = DateTime.UtcNow;
        if (state.LastPulse != DateTime.MinValue)
        {
            var deltaSeconds = (now - state.LastPulse).TotalSeconds;
            if (deltaSeconds > 0)
            {
                state.CurrentPowerW = state.WhPerPulse * 3600.0 / deltaSeconds;
            }
        }
        state.LastPulse = now;
    }

    public async Task RunAsync(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            foreach (var kv in _pins)
            {
                var state = kv.Value;

                var msg = new
                {
                    pin = state.Pin,
                    pulsesPerKWh = state.PinConfig.PulsesPerKWh,
                    power_W = Math.Round(state.CurrentPowerW, 3),
                    energy_kWh = Math.Round(state.EnergyKWh, 3),
                    timestamp = DateTime.UtcNow
                };

                var payload = JsonSerializer.Serialize(msg);
                var mqttMessage = new MqttApplicationMessageBuilder()
                    .WithTopic($"{_config.MqttConfig.TopicBase}{state.PinConfig.Name}")
                    .WithPayload(payload)
                    .WithQualityOfServiceLevel(MQTTnet.Protocol.MqttQualityOfServiceLevel.ExactlyOnce)
                    .Build();

                await _mqttClient.PublishAsync(mqttMessage, token);
                _logger.LogInformation("Name: {Name}, Pin {pin}: {power:F3} W, {energy:F3} kWh -> MQTT",
                    state.PinConfig.Name, state.Pin, state.CurrentPowerW, state.EnergyKWh);
            }

            await Task.Delay(_config.MqttConfig.PublishIntervalMs, token);
        }
    }
}
