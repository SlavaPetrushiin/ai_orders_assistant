using Services.Repositories;

public sealed class OrderRepository(NpgsqlDataSource dataSource) : IOrderRepository
{

    public async Task<Order?> GetByUserAndOrderAsync(int userId, int orderId)
    {
        await using var command = dataSource.CreateCommand("""
			SELECT id, user_id, city, address, status, expected_delivery_date, created_at
			FROM orders WHERE user_id = $1 AND id = $2
			""");

        command.Parameters.AddWithValue(userId);
        command.Parameters.AddWithValue(orderId);

        await using var reader = await command.ExecuteReaderAsync();

        if (!await reader.ReadAsync()) return null;

        return new Order
        {
            Id = reader.GetInt32(0),
            UserId = reader.GetInt32(1),
            City = reader.GetString(2),
            Address = reader.GetString(3),
            Status = Enum.Parse<OrderStatus>(reader.GetString(4), ignoreCase: true),
            ExpectedDeliveryDate = reader.IsDBNull(5) ? null : reader.GetDateTime(5),
            CreatedAt = reader.GetDateTime(6),
        };
    }
}
