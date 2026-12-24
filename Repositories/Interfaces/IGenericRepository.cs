namespace Pharma_Track.Repositories.Interfaces;

public interface IGenericRepository<T> where T : class
{
    Task<IEnumerable<T>> GetAllAsync();
    Task<T?> GetByIdAsync(int id);
    Task<int> AddAsync(T entity);       // returns the new Id
    Task<bool> UpdateAsync(T entity);
    Task<bool> DeleteAsync(int id);
}