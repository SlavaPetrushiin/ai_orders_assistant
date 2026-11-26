namespace Services;

public interface IChatService
{
    Task<string> ChatAsync(string dialog_id, string message);
    Task DeleteAsync(string dialog_id);
}

public class ChatService : IChatService
{
    private readonly AIAgent _agent;
    private readonly IDialogArchive _archive;

    public ChatService(AIAgent agent, IDialogArchive archive)
    {
        _agent = agent;
        _archive = archive;
    }

    public async Task<string> ChatAsync(string dialog_id, string message)
    {
        AgentSession session;

        var storedJson = await _archive.LoadAsync(dialog_id);

        if (!string.IsNullOrWhiteSpace(storedJson))
        {
            using JsonDocument stored = JsonDocument.Parse(storedJson);
            session = await _agent.DeserializeSessionAsync(stored.RootElement);
            Console.WriteLine($"Архив восстановлен ${dialog_id}");
        }
        else
        {
            session = await _agent.CreateSessionAsync();
            Console.WriteLine($"Создан новый архив ${dialog_id}");
        }

        AgentResponse response = await _agent.RunAsync(message, session);

        JsonElement updated = await _agent.SerializeSessionAsync(session);

        await _archive.StoreAsync(dialog_id, updated.GetRawText());

        return response.Text;
    }

    public async Task DeleteAsync(string dialog_id)
    {
        await _archive.DeleteAsync(dialog_id);
    }
}
