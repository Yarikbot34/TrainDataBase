
namespace Domain.DTO;

public class RouteFilterDto
{
    public List<PeriodDto>? period { get; set; }
    public List<string>? numbers { get; set; }
    public List<string>? StationsFrom { get; set; }
    public List<string>? StationsTo { get; set; }
    
    public bool IsEmpty => period is not { Count: > 0 } && numbers is not { Count: > 0 } &&
                           StationsFrom is not { Count: > 0 } && StationsTo is not { Count: > 0 };
}
