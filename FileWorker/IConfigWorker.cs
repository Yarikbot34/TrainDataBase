namespace FileWorker;

public interface IConfigWorker
{
    Task CreateStationsJson(MemoryStream stream);
    Task GetStationsFromJson(FileStream fs);
}