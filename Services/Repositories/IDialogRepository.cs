namespace Services.Repositories;

public interface IDialogRepository : IBaseRepository<string, string>
{
	Task StoreAsync(string dialogId, string sessionJson);
	Task DeleteAsync(string dialogId);
}
