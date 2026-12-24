using Pharma_Track.ViewModels.Dashboard;

namespace Pharma_Track.Repositories.Interfaces;

public interface IDashboardRepository
{
    Task<DashboardSummary> GetSummaryAsync();
}
