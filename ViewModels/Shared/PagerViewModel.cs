namespace Pharma_Track.ViewModels.Shared;

public class PagerViewModel
{
    public int Page { get; init; }
    public int TotalPages { get; init; }
    public string Action { get; init; } = "Index";
    public Dictionary<string, string> Route { get; init; } = new();

    public Dictionary<string, string> RouteFor(int page)
    {
        var d = new Dictionary<string, string>(Route) { ["page"] = page.ToString() };
        return d;
    }
}