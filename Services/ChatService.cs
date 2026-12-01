using Services.Repositories;
using Shared.Exceptions;

namespace Services;

public interface IChatService
{
    Task<string> ChatAsync(int user_id, string dialog_id, string message);
    Task DeleteAsync(int user_id, string dialog_id);
}

public class ChatService : IChatService
{
    private readonly AIAgent _agent;
    private readonly IDialogRepository _archive;
    private readonly IUserRepository _userRepository;
    private readonly UserCardProvider _userCardProvider;

    public ChatService(AIAgent agent, IDialogRepository archive, UserCardProvider userCardProvider, IUserRepository userRepository)
    {
        _agent = agent;
        _archive = archive;
        _userRepository = userRepository;
        _userCardProvider = userCardProvider;
    }

    public async Task<string> ChatAsync(int userId, string dialogId, string message)
    {
        AgentSession session;

        var storedJson = await _archive.GetUserDialogAsync(userId, dialogId);

        if (!string.IsNullOrWhiteSpace(storedJson))
        {
            using JsonDocument stored = JsonDocument.Parse(storedJson);
            session = await _agent.DeserializeSessionAsync(stored.RootElement);
            Console.WriteLine($"Архив восстановлен {dialogId}");
        }
        else
        {
            session = await _agent.CreateSessionAsync();
            Console.WriteLine($"Создан новый архив {dialogId}");
        }

        var userCard = _userCardProvider.GetCard(session);

        if (string.IsNullOrWhiteSpace(userCard.Name))
        {
            User? user = await _userRepository.GetByIdAsync(userId);
            if (user is null)
            {
                throw new NotFoundException("Пользователь не найден");
            }

            userCard.Name = user.Name;
            userCard.PreferredDeliveryTime = user.PreferredDeliveryTime?.ToString("HH:mm");
        }

        AgentResponse response;

        try
        {
            response = await _agent.RunAsync(message, session);
        }
        catch (Exception ex) when (ex is HttpRequestException or ClientResultException)
        {
            throw new ServiceUnavailableException("Модель недоступна");
        }


        JsonElement updated = await _agent.SerializeSessionAsync(session);

        await _archive.StoreAsync(userId, dialogId, updated.GetRawText());

        return response.Text;
    }

    public async Task DeleteAsync(int userId, string dialog_id)
    {
        await _archive.DeleteAsync(userId, dialog_id);
    }
}
