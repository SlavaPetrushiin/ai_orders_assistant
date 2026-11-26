public interface IDialogArchive
{
	Task<string?> LoadAsync(string dialogId);
	Task StoreAsync(string dialogId, string sessionJson);
	Task DeleteAsync(string dialogId);
}

// ЗАДАНИЕ. Реализовать три метода поверх таблицы dialogs (см. db/init.sql):
//
//     dialog_id    text PRIMARY KEY
//     session_json jsonb NOT NULL
//     updated_at   timestamptz NOT NULL DEFAULT now()
//
// Подключение уже готово: NpgsqlDataSource приходит в конструктор из DI,
// строка подключения лежит в appsettings.json.
//
// Подсказки:
//   - соединение берётся так:  await using var command = dataSource.CreateCommand(sql);
//   - параметры:               command.Parameters.AddWithValue(dialogId);
//                              с $1, $2 в тексте запроса
//   - одно значение:           await command.ExecuteScalarAsync()
//   - без результата:          await command.ExecuteNonQueryAsync()
//   - сохранение одним запросом: INSERT ... ON CONFLICT (dialog_id) DO UPDATE SET ...
public sealed class PostgresDialogArchive(NpgsqlDataSource dataSource)
	: IDialogArchive
{
	public async Task<string?> LoadAsync(string dialogId)
	{
		await using var command = dataSource.CreateCommand("SELECT session_json FROM dialogs WHERE dialog_id = $1");
		command.Parameters.AddWithValue(dialogId);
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
		await using var command = dataSource.CreateCommand("DELETE FROM dialogs WHERE dialog_id = $1");
		command.Parameters.AddWithValue(dialogId);
		await command.ExecuteNonQueryAsync();
	}
}
