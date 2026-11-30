using System.ComponentModel;
using Services.Repositories;

public class OrderService(IHttpContextAccessor httpContextAccessor)
{
    [Description(
    """
    Возвращает один конкретный заказ пользователя.
    Вызывать только если явно передан id заказа.
    """
  )]
    async public Task<object?> GetOrderAsync(
        [Description("Id заказа, тип int, например 1")]
        int orderId,
        AIFunctionArguments args,
        IServiceProvider services
    )
    {
        Console.WriteLine($"--- ИНСТРУМЕНТ ВЫЗВАН: Заказ №{orderId} ---");

        if (args.Context?.TryGetValue("UserId", out var userIdObj) != true || userIdObj is not int userId)
        {
            Console.WriteLine("!!! ОШИБКА: UserId не передан в контекст !!!");
            return "Системная ошибка: не удалось определить пользователя.";
        }

        Console.WriteLine($"--- ID Пользователя: {userId} ---");

        using var scope = services.CreateScope();
        var repo = scope.ServiceProvider.GetRequiredService<IOrderRepository>();
        var result = await repo.GetByUserAndOrderAsync(userId, orderId);

        if (result == null)
        {
            Console.WriteLine($"--- Заказ №{orderId} НЕ НАЙДЕН для пользователя {userId} ---");
            return $"Заказ №{orderId} не найден в системе.";
        }

        Console.WriteLine($"--- Заказ найден: {result.City}, статус {result.Status} ---");
        return result;
    }
}