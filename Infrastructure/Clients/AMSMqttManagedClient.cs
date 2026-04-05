using Application.Interface;
using DataLayer.Application.Interface;
using DataLayer.Domain.Common.Enum;
using DataLayer.Domain.Entities;
using DataLayer.Domain.Models.AmsLeser;
using DataLayer.Infrastructure.Clients;
using DataLayer.Infrastructure.Interface;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;

namespace Infrastructure.Clients;

internal class AMSMqttManagedClient : MqttManagedClient, IMqttManagedClient
{
    private readonly IConfig _config;
    private readonly IDetailRepository<Detail> _detailRepository;
    private readonly ILocationRepository<Location> _locationRepository;
    private readonly ILogger<AMSMqttManagedClient> _logger;
    private readonly IConfiguration _configuration;
    
    private readonly SemaphoreSlim _locationLock = new SemaphoreSlim(1, 1);
    private int _counter = 0;
    private Location? _cacheLocation = null;

    public AMSMqttManagedClient(IConfig config
        , IDetailRepository<Detail> detailRepository
        , ILocationRepository<Location> locationRepository
        , ILogger<AMSMqttManagedClient> logger
        , IConfiguration configuration) : base(config, logger, configuration)
    {
        _config = config;
        _detailRepository = detailRepository;
        _locationRepository = locationRepository;
        _logger = logger;
        _configuration = configuration;
        _counter = 0;
    }

    public override async Task Save(AMSReaderData data)
    {        if (data.Data == null)
        {
            _logger.LogWarning("Ignoring MQTT message because deserialization returned null.");
            return;
        }
        // Load once per process lifetime because location is static during runtime
        if (_cacheLocation != null)
        {
            await _locationLock.WaitAsync();
            try
            {
                var locationId = _config.ApplicationSettingsConfig.LocationId();

                    var location = (await _locationRepository.Find(w => w.LocationId == locationId,
                        CancellationToken.None)).First();

                    if (location == null)
                    {
                        _logger.LogWarning("Location not found for id {LocationId}", locationId);
                        return;
                    }

                    _cacheLocation = location;
            }
            finally
            {
                _locationLock.Release();
            }
        }

        //var location = _config.ApplicationSettingsConfig.LocationId();
        _counter++;

        var detail = new Detail()
        {
            MeasurementId = Guid.NewGuid(),
            TimeStamp = data.TimeStamp,
            ObisCode = "1-0:1.7.0.255",
            Name = "Active power",
            ValueStr = "Active power",
            ObisCodeId = ObisCodeId.PowerUsed,
            Unit = "kW",
            Location = _cacheLocation,
            ValueNum = (decimal)data.Data.P / 1000
        };

        Console.WriteLine(
            $"{DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.zzz")}:{JsonConvert.SerializeObject(detail)}");

        _detailRepository.Add(detail);

        if (_counter > _config.MqttConfig.MQTTDelayCountBeforeSaveToDb())
        {
            _counter = 0;
            _detailRepository.SaveChangesAsync(new CancellationToken());
        }

        return;
    }
}