using Services.Repositories;

public sealed class DialogRepository(NpgsqlDataSource dataSource) : IDialogRepository
{
	public async Task<string?> GetByIdAsync(string id)
	{
		await using var command = dataSource.CreateCommand(
			"SELECT session_json FROM dialogs WHERE dialog_id = $1");
		command.Parameters.AddWithValue(id);
		var result = await command.ExecuteScalarAsync();
		return result as string;
	}

	public async Task StoreAsync(string dialogId, string sessionJson)
	{
		await using var command = dataSource.CreateCommand("""
			INSERT INTO dialogs (dialog_id, session_json)
			VALUES ($1, $2)
			ON CONFLICT (dialog_id)
			DO UPDATE SET
			session_json = EXCLUDED.session_json,
			updated_at = now()
			""");
		command.Parameters.AddWithValue(dialogId);
		command.Parameters.AddWithValue(sessionJson);
		await command.ExecuteNonQueryAsync();
	}

	public async Task DeleteAsync(string dialogId)
	{
		await using var command = dataSource.CreateCommand(
			"DELETE FROM dialogs WHERE dialog_id = $1");
		command.Parameters.AddWithValue(dialogId);
		await command.ExecuteNonQueryAsync();
	}
}
