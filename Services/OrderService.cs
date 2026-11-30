using System.ComponentModel;
using Services.Repositories;

public class OrderService(IHttpContextAccessor httpContextAccessor, IOrderRepository orders)
{
	[Description(
	"""
	Возвращает один конкретный заказ пользователя.
	Вызывать только если явно передан id заказа.
	""")]
	public async Task<object?> GetOrderAsync(
		[Description("Id заказа, тип int, например 1")]
		int orderId)
	{
		Console.WriteLine($"--- ИНСТРУМЕНТ ВЫЗВАН: Заказ №{orderId} ---");

		if (!int.TryParse(httpContextAccessor.HttpContext?.Request.Headers["X-User-Id"], out var userId))
		{
			Console.WriteLine("!!! ОШИБКА: заголовок X-User-Id отсутствует !!!");
			return "Системная ошибка: не удалось определить пользователя.";
		}

		Console.WriteLine($"--- ID Пользователя: {userId} ---");

		var result = await orders.GetByUserAndOrderAsync(userId, orderId);

		if (result == null)
		{
			Console.WriteLine($"--- Заказ №{orderId} НЕ НАЙДЕН для пользователя {userId} ---");
			return $"Заказ №{orderId} не найден в системе.";
		}

		Console.WriteLine($"--- Заказ найден: {result.City}, статус {result.Status} ---");
		return result;
	}
}
