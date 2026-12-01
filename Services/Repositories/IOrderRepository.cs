namespace Services.Repositories;

public interface IOrderRepository : IBaseRepository<Order, int>
{
    public Task<Order?> GetByUserAndOrderAsync(int userId, int orderId);
}
