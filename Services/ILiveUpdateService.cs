namespace Pharma_Track.Services;

public interface ILiveUpdateService
{
    Task SaleCompletedAsync(int saleId, IReadOnlyCollection<int> soldMedicineIds);
}
