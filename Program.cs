using DotNetEnv;
using Services;
using Services.Repositories;
using Shared.Exceptions;
using Shared.Exceptions.Handler;

Env.TraversePath().Load();

var builder = WebApplication.CreateBuilder(args);

// --- Готово: подключение к Postgres ---------------------------------------
// Строка подключения — в appsettings.json, база поднимается docker-compose.yml
var connectionString =
	builder.Configuration.GetConnectionString("Dialogs")
	?? throw new InvalidOperationException(
		"Не задана строка подключения Dialogs"
	);

builder.Services.AddHttpContextAccessor();
builder.Services.AddExceptionHandler<CustomExceptionHandler>();

// NpgsqlDataSource — пул соединений, один на приложение
builder.Services.AddSingleton<UserCardProvider>();
builder.Services.AddSingleton(NpgsqlDataSource.Create(connectionString));

builder.Services.AddScoped<IChatService, ChatService>();
builder.Services.AddSingleton<OrderService>();

// Вот здесь и происходит выбор хранилища: сервису достаётся IDialogRepository,
// а какой именно — решает эта строка
builder.Services.AddSingleton<IDialogRepository, DialogRepository>();
builder.Services.AddSingleton<IUserRepository, UserRepository>();
builder.Services.AddSingleton<IOrderRepository, OrderRepository>();

// --- Готово: клиент к локальной модели ------------------------------------
/*var ollamaEndpoint = builder.Configuration["Ollama:Endpoint"]!;
var ollamaModel = builder.Configuration["Ollama:Model"]!;*/
string apiKey = Environment.GetEnvironmentVariable("API_KEY")!;
string model = Environment.GetEnvironmentVariable("MODEL")!;
string endpoint = Environment.GetEnvironmentVariable("BASE_URL_POLZA")!;

IChatClient chatClient = new OpenAIClient(
	new ApiKeyCredential(apiKey),
	new OpenAIClientOptions { Endpoint = new Uri(endpoint) }
)
	.GetChatClient(model)
	.AsIChatClient();

builder.Services.AddSingleton(chatClient);

// --- Готово: агент службы поддержки ---------------------------------------
// Агент неизменяем и состояния не держит, поэтому регистрируется синглтоном
var instructions = """
Вы — оператор службы поддержки интернет-магазина.
Отвечайте кратко, вежливо и только по-русски.
Номер заказа берите из переписки. Если покупатель просит напомнить номер,
повторите тот, который он уже называл, даже если такого заказа нет в базе.
Пример: «Вы называли 77104. Заказ с таким номером не найден».
Если номер ещё ни разу не называли — попросите его назвать.
Статус, срок, город и адрес называйте только по ответу GetOrderAsync.
Если инструмент вернул «не найден» или его не вызывали — этих сведений не придумывайте.
""";

builder.Services.AddSingleton<AIAgent>(sp =>
{
	var chatClient = sp.GetRequiredService<IChatClient>();
	var UserCardProvider = sp.GetRequiredService<UserCardProvider>();
	var orderService = sp.GetRequiredService<OrderService>();
	return chatClient.AsAIAgent(
		new ChatClientAgentOptions
		{
			Name = "OrderSupport",
			ChatOptions = new ChatOptions
			{
				Instructions = instructions,
				Tools = [
					AIFunctionFactory.Create(orderService.GetOrderAsync)
				]
			},
			AIContextProviders = [UserCardProvider],
		}
	);
});

var app = builder.Build();

app.UseExceptionHandler();

app.MapPost(
	"/api/chat",
	async (HttpContext context, ChatRequest request, IChatService chatService) =>
	{
		if (!int.TryParse(context.Request.Headers["X-User-Id"], out var userId))
		{
			throw new ValidationException(new Dictionary<string, string[]>()
			{
				["X-User-Id"] = ["Заголовок X-User-Id обязателен и должен быть числом"]
			});
		}

		var result = await chatService.ChatAsync(userId, request.DialogId, request.Message);

		return Results.Ok(new { response = result });
	}
);


app.MapDelete(
	"/api/chat/{dialogId}",
	async (HttpContext context, string dialogId, IChatService chatService) =>
	{
		if (!int.TryParse(context.Request.Headers["X-User-Id"], out var userId))
			return Results.BadRequest("Заголовок X-User-Id обязателен и должен быть числом");

		await chatService.DeleteAsync(userId, dialogId);

		return Results.NoContent();
	}
);

app.Run();

// Тело запроса на разговор
record ChatRequest(string DialogId, string Message);
