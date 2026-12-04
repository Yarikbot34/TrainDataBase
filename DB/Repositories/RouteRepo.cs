using Domain.Classes;
using Domain.DTO;
using Microsoft.EntityFrameworkCore;

namespace DB.Repositories;

public class RouteRepo : IRouteRepo
{
    private readonly AppDbContext ldb;

    public RouteRepo(AppDbContext db)
    {
        ldb = db;
    }

    public async Task WriteRouteAsync(Route route)
    {
        ldb.Routes.Add(route);
        await ldb.SaveChangesAsync();
    }

    public async Task WriteRoutesAsync(IEnumerable<Route> routes)
    {
        ldb.Routes.AddRange(routes);
        await ldb.SaveChangesAsync();
    }

    public async Task<List<Route>> GetAllRoutesAsync()
    {
        var asnw = await ldb.Routes.ToListAsync();
        return asnw;
    }

    public async Task<List<Route>> GetAllRoutesWithTrainsAsync()
    {
        var answ = await ldb.Routes
            .Include(r => r.Trains)
            .ThenInclude(t => t.StationFrom)
            .Include(r => r.Trains)
            .ThenInclude(t => t.StationTo)
            .Include(r => r.Trains)
            .ThenInclude(t => t.StationMiddle)
            .ToListAsync();
        return answ;
    }

    public async Task<Route> GetRouteByIdAsync(int routeId)
    {
        var answ = await ldb.Routes
            .FirstOrDefaultAsync(r => r.RouteId == routeId);
        return answ;
    }

    public async Task<List<Route>> GetRoutesByFilterAsync(RouteFilterDto filter, bool includeTrains = false)
    {
        var query = ldb.Routes.AsQueryable();
        if (includeTrains)
        {
            query = query.Include(r => r.Trains).ThenInclude(t => t.StationFrom)
                .Include(r => r.Trains).ThenInclude(t => t.StationTo)
                .Include(r => r.Trains).ThenInclude(t => t.StationMiddle);
        }

        if (filter.numbers is { Count: > 0 })
        {
            var numbers = Normalize(filter.numbers);
            query = query.Where(r => numbers.Contains(r.RouteNumber));
        }

        if (filter.StationsFrom is { Count: > 0 })
        {
            var stations = Normalize(filter.StationsFrom);
            query = query.Where(r => r.Trains.Any(t => stations.Contains(t.StationFrom.Name)));
        }

        if (filter.StationsTo is { Count: > 0 })
        {
            var stations = Normalize(filter.StationsTo);
            query = query.Where(r => r.Trains.Any(t => stations.Contains(t.StationTo.Name)));
        }

        var routes = await query.ToListAsync();
        if (filter.period is { Count: > 0 })
        {
            routes = routes.Where(r => filter.period.Any(p =>
                p.Year == r.Year && p.Months.Contains(r.Month))).ToList();
        }

        return routes;

        static List<string> Normalize(List<string> values) =>
            values.Where(value => !string.IsNullOrWhiteSpace(value))
                .Select(value => value.Trim()).ToList();
    }

    public async Task<List<Route>> GetRoutesByYearListAsync(List<int> years, bool includeTrains = false)
    {
        List<Route> answ = null;
        if (includeTrains)
        {
            answ = await ldb.Routes
                .Where(r => years.Contains(r.Year))
                .Include(r => r.Trains)
                .ThenInclude(t => t.StationFrom)
                .Include(r => r.Trains)
                .ThenInclude(t => t.StationTo)
                .Include(r => r.Trains)
                .ThenInclude(t => t.StationMiddle)
                .ToListAsync();
        }
        else
        {
            answ = await ldb.Routes
                .Where(r => years.Contains(r.Year))
                .ToListAsync();   
        }
        return answ;
    }

    public async Task<Route?> GetRoutesByYearMonthAndNumberAsync(int year, int month, string number,
        bool includeTrains = false)
    {
        var answ = await ldb.Routes.FirstOrDefaultAsync(r => r.Year == year &&
                                              r.Month == month &&
                                              r.RouteNumber == number);
        return answ;
    }
}