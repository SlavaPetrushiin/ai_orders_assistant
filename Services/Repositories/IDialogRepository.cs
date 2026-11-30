namespace Services.Repositories;

public interface IDialogRepository
{
	Task<string?> GetUserDialogAsync(int userId, string dialogId);
	Task StoreAsync(int userId, string dialogId, string sessionJson);
	Task DeleteAsync(int userId, string dialogId);
}
