namespace Services.Repositories;

public interface IBaseRepository<T, K>
{
    Task<T?> GetByIdAsync(K id);
}