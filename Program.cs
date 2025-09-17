using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MQTTnet;
using s0mqtt;
using s0mqtt.DTO;

// Konfiguration laden
var configuration = new ConfigurationBuilder()
    .SetBasePath(Directory.GetCurrentDirectory())
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
    .Build();

// DI-Container aufbauen
var services = new ServiceCollection();
services.AddSingleton<IConfiguration>(configuration);
services.AddSingleton<IConfigurationRoot>(configuration);
services.AddLogging(builder =>
{
    //builder.AddConfiguration(configuration.GetSection("Logging"));
    builder.AddConsole(); // respektiert "Logging:Console" aus appsettings.json
});
var config = configuration.Get<Config>();
services.AddSingleton(config);

// MQTT Client konfigurieren
var mqttFactory = new MqttClientFactory();
var mqttClient = mqttFactory.CreateMqttClient();
var mqttOptions = new MqttClientOptionsBuilder()
    .WithTcpServer(config.MqttConfig.Broker, config.MqttConfig.Port)
    .WithCredentials(config.MqttConfig.Username, config.MqttConfig.Password)
    .WithClientId(config.MqttConfig.ClientId)
    .Build();

await mqttClient.ConnectAsync(mqttOptions, CancellationToken.None);
Console.WriteLine("MQTT verbunden.");

services.AddSingleton<IMqttClient>(mqttClient);
services.AddSingleton<PinWorker>();

// ServiceProvider bauen
var provider = services.BuildServiceProvider();
var worker = provider.GetRequiredService<PinWorker>();

// Worker starten
await worker.RunAsync(CancellationToken.None);
