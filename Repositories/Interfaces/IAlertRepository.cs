using Pharma_Track.ViewModels.Alerts;

namespace Pharma_Track.Repositories.Interfaces;

public interface IAlertRepository
{
    Task<AlertsViewModel> GetAlertsAsync();
}