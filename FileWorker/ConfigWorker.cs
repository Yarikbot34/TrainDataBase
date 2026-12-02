using System.Text.Json;
using Domain.Classes;
using DB.Repositories;

namespace FileWorker;

public class ConfigWorker : IConfigWorker
{
    private readonly IStationRepo _stationRepo;

    public ConfigWorker(IStationRepo stationRepo)
    {
        _stationRepo = stationRepo;
    }

    private sealed record SmallStation(string Name, string StationClass);

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true
    };

    public async Task CreateStationsJson(MemoryStream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        if (!stream.CanWrite) throw new ArgumentException("Поток недоступен для записи.", nameof(stream));

        var stations = await _stationRepo.GetAllStationsAsync();
        var export = stations
            .OrderBy(station => station.Name)
            .Select(station => new SmallStation(station.Name, station.Class ?? string.Empty));

        await JsonSerializer.SerializeAsync(stream, export, JsonOptions);
    }

    public async Task GetStationsFromJson(FileStream fs)
    {
        ArgumentNullException.ThrowIfNull(fs);
        if (!fs.CanRead) throw new ArgumentException("Файл недоступен для чтения.", nameof(fs));

        List<SmallStation>? imported;
        try
        {
            imported = await JsonSerializer.DeserializeAsync<List<SmallStation>>(fs, JsonOptions);
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException("Файл станций содержит некорректный JSON.", ex);
        }

        if (imported is null)
            throw new InvalidDataException("Файл станций должен содержать JSON-массив.");

        var validStations = imported
            .Where(station => station is not null && !string.IsNullOrWhiteSpace(station.Name))
            .Select(station => new SmallStation(station.Name.Trim(), station.StationClass?.Trim() ?? string.Empty))
            .GroupBy(station => station.Name, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .ToList();

        var existingStations = await _stationRepo.GetAllStationsAsync();
        var existingNames = existingStations
            .Select(station => station.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var stationsToAdd = validStations
            .Where(station => existingNames.Add(station.Name))
            .Select(station => new Station
            {
                Name = station.Name,
                Class = station.StationClass,
                InUse = false,
                IsOnMap = false
            })
            .ToList();

        if (stationsToAdd.Count > 0)
            await _stationRepo.WriteStationsAsync(stationsToAdd);
    }
}
