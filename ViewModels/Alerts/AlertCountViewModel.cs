namespace Pharma_Track.ViewModels.Alerts;

public class AlertCountViewModel
{
    public int Total { get; set; }
    public bool HasUrgent { get; set; }   // expired, or expiring within 30 days
}