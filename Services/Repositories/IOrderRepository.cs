namespace Services.Repositories;

public interface IOrderRepository : IBaseRepository<Order, int>
{
    public Task<Order?> GetByUserAndOrderAsync(int user_id, int order_id);
}
