using Services.Repositories;

public sealed class DialogRepository(NpgsqlDataSource dataSource) : IDialogRepository
{
	public async Task<string?> GetUserDialogAsync(int userId, string id)
	{
		await using var command = dataSource.CreateCommand(
			"SELECT session_json FROM dialogs WHERE user_id = $1 AND dialog_id = $2");
		command.Parameters.AddWithValue(userId);
		command.Parameters.AddWithValue(id);
		var result = await command.ExecuteScalarAsync();
		return result as string;
	}

	public async Task StoreAsync(int userId, string dialogId, string sessionJson)
	{
		await using var command = dataSource.CreateCommand("""
			INSERT INTO dialogs (user_id, dialog_id, session_json)
			VALUES ($1, $2, $3)
			ON CONFLICT (user_id, dialog_id)
			DO UPDATE SET
			session_json = EXCLUDED.session_json,
			updated_at = now()
			""");
		command.Parameters.AddWithValue(userId);
		command.Parameters.AddWithValue(dialogId);
		command.Parameters.AddWithValue(sessionJson);
		await command.ExecuteNonQueryAsync();
	}

	public async Task DeleteAsync(int userId, string dialogId)
	{
		await using var command = dataSource.CreateCommand(
			"DELETE FROM dialogs WHERE user_id = $1 AND dialog_id = $2");
		command.Parameters.AddWithValue(userId);
		command.Parameters.AddWithValue(dialogId);
		await command.ExecuteNonQueryAsync();
	}
}
