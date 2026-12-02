using Domain.DTO;
using Microsoft.AspNetCore.Mvc;
using Services;
using FileWorker;
using Microsoft.AspNetCore.Authorization;

namespace API.Controllers;


[ApiController]
[Route("api/v1/file")]
[Authorize(Roles = "Admin, Upload")]
public class InputFileController : ControllerBase
{
    private readonly IFileWorker _fileWorker;
    private readonly ITrainService _trainService;
    private readonly IConfigWorker _configWorker;
    
    public InputFileController(IFileWorker fileWorker, ITrainService trainService, IConfigWorker configWorker)
    {
        _fileWorker = fileWorker;
        _trainService = trainService;
        _configWorker = configWorker;
    }
    
    [HttpPost("input")]
    public async Task<IActionResult> InputDataFromFile(UploadFileDto uploadDto)
    {
        var file = uploadDto.file;
        uploadDto.year = uploadDto.year > 1000 ? uploadDto.year % 1000 : uploadDto.year;
        uploadDto.description = String.IsNullOrEmpty(uploadDto.description) ? "" : uploadDto.description;
        int yearlng = uploadDto.year + 2000;
        if (yearlng > DateTime.Today.Year || (yearlng == DateTime.Today.Year && uploadDto.month > DateTime.Today.Month))
        {
            return BadRequest("Этот период ещё не прожит");
        }
        
        var path = Path.Combine(Directory.GetCurrentDirectory(), file.FileName);
        using (var stream = new FileStream(path, FileMode.Create))
        {
            await file.CopyToAsync(stream);
        }
        var fs = new FileStream(path, FileMode.Open, FileAccess.Read);
        try
        {
            var trainWithNoDesc = await _fileWorker.ExtractFromFile(fs, uploadDto, User);
            return Ok(trainWithNoDesc);
            
        } catch (Exception ex)
        {
            Console.WriteLine(ex.Message);
            return Conflict(ex.Message);
        }
        finally
        {
            fs.Close();
            System.IO.File.Delete(path);
        }
    }
    
    [HttpPatch("input/addDesc/{id}")]
    public async Task<IActionResult> UpdateTrainDesc(int id, TrainDto dto)
    {
        if (User.Identity is not null)
        {
            await _trainService.AddTrainDescById(id, dto, User);
            return Ok();
        }
        else return BadRequest("Ошибка авторизации");
    }
    
    [HttpPost("download/routes")]
    [Authorize(Roles = "Admin, Upload, View")]
    public async Task<IActionResult> DownloadRoutes(RouteFilterDto filter)
    {
        using (var buffer = new MemoryStream())
        {
            try
            {
                string name = await _fileWorker.CreateFile(filter, buffer);
                return File(buffer.ToArray(), "application/octet-stream", name);
            }
            catch (Exception e)
            {
                return BadRequest(e.Message);
            }
        }
    }

    [HttpGet("stationList")]
    public async Task<IActionResult> DownloadStationList()
    {
        using var buffer = new MemoryStream();
        try
        {
            await _configWorker.CreateStationsJson(buffer);
            return File(buffer.ToArray(), "application/json", "stations.tdbl");
        }
        catch (Exception ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpPost("importStations")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> ImportStations([FromForm] IFormFile? file)
    {
        if (file is null || file.Length == 0)
            return BadRequest("Необходимо загрузить файл.");

        if (!string.Equals(Path.GetExtension(file.FileName), ".tdbl", StringComparison.OrdinalIgnoreCase))
            return BadRequest("Поддерживаются только файлы с расширением .tdbl.");

        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.tdbl");
        try
        {
            await using (var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write))
                await file.CopyToAsync(output);

            await using var input = new FileStream(path, FileMode.Open, FileAccess.Read);
            await _configWorker.GetStationsFromJson(input);
            return Ok();
        }
        catch (Exception ex)
        {
            return BadRequest(ex.Message);
        }
        finally
        {
            if (System.IO.File.Exists(path))
                System.IO.File.Delete(path);
        }
    }
    
}
