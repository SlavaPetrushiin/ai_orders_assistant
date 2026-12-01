namespace Services.Repositories;

public interface IOrderRepository
{
    public Task<Order?> GetByUserAndOrderAsync(int userId, int orderId);
}
