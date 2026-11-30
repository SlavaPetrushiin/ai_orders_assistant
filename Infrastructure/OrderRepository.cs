using Services.Repositories;

public sealed class OrderRepository(NpgsqlDataSource dataSource) : IOrderRepository
{
    public async Task<User?> GetByIdAsync(int id)
    {
        await using var command = dataSource.CreateCommand("""
			SELECT id, name, email, preferred_delivery_time
			FROM users
			WHERE id = $1
			""");
        command.Parameters.AddWithValue(id);
        await using var reader = await command.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
            return null;

        return new User
        {
            Id = reader.GetInt32(0),
            Name = reader.GetString(1),
            Email = reader.GetString(2),
            PreferredDeliveryTime = reader.IsDBNull(3)
                ? null
                : reader.GetFieldValue<TimeOnly>(3),
        };
    }

    public async Task<Order?> GetByUserAndOrderAsync(int userId, int orderId)
    {
        Console.WriteLine("Я тут");
        await using var command = dataSource.CreateCommand("""
			SSELECT id, user_id, city, address, status, expected_delivery_date, created_at
			FROM orders WHERE user_id = $1 AND id = $2
			""");

        command.Parameters.AddWithValue(userId);
        command.Parameters.AddWithValue(orderId);
        Console.WriteLine("Я тут 2");
        await using var reader = await command.ExecuteReaderAsync();

        Console.WriteLine("!!!!!!!!!!!!!!!!!");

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

    Task<Order?> IBaseRepository<Order, int>.GetByIdAsync(int id)
    {
        throw new NotImplementedException();
    }
}
