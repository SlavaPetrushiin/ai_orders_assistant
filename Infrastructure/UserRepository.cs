using Services.Repositories;

public sealed class UserRepository(NpgsqlDataSource dataSource) : IUserRepository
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
}
