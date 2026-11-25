using DotNetEnv;

Env.TraversePath().Load();

var builder = WebApplication.CreateBuilder(args);

// --- Готово: подключение к Postgres ---------------------------------------
// Строка подключения — в appsettings.json, база поднимается docker-compose.yml
var connectionString =
	builder.Configuration.GetConnectionString("Dialogs")
	?? throw new InvalidOperationException(
		"Не задана строка подключения Dialogs"
	);

// NpgsqlDataSource — пул соединений, один на приложение
builder.Services.AddSingleton(NpgsqlDataSource.Create(connectionString));

// Вот здесь и происходит выбор хранилища: сервису достаётся IDialogArchive,
// а какой именно — решает эта строка
builder.Services.AddSingleton<IDialogArchive, PostgresDialogArchive>();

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
Помогаете покупателю с его заказом: сроки, доставка, изменения.
Отвечайте кратко, вежливо и только по-русски.
Если номер заказа неизвестен — попросите его назвать.
""";

builder.Services.AddSingleton<AIAgent>(sp =>
	sp.GetRequiredService<IChatClient>()
		.AsAIAgent(name: "OrderSupport", instructions: instructions)
);

var app = builder.Build();

// --- ЗАДАНИЕ: разговор с памятью ------------------------------------------
// Реализуйте цикл «достать → прогнать → сохранить»:
//   1. взять сессию из архива по request.DialogId;
//   2. если её нет — создать новую через CreateSessionAsync();
//      если есть — поднять через DeserializeSessionAsync();
//   3. прогнать реплику: agent.RunAsync(request.Message, session);
//   4. сериализовать сессию обратно и сохранить в архив;
//   5. вернуть текст ответа.
// Шаг 4 обязателен: без него потеряется текущий обмен, причём молча.
app.MapPost(
	"/api/chat",
	async (ChatRequest request, AIAgent agent, IDialogArchive archive) =>
	{
		AgentSession session;

		var storedJson = await archive.LoadAsync(request.DialogId);

		if (!string.IsNullOrWhiteSpace(storedJson))
		{
			using JsonDocument stored = JsonDocument.Parse(storedJson);
			session = await agent.DeserializeSessionAsync(stored.RootElement);
			Console.WriteLine($"Архив восстановлен ${request.DialogId}");
		}
		else
		{
			session = await agent.CreateSessionAsync();
			Console.WriteLine($"Создан новый архив ${request.DialogId}");
		}

		AgentResponse response = await agent.RunAsync(request.Message, session);

		JsonElement updated = await agent.SerializeSessionAsync(session);

		await archive.StoreAsync(request.DialogId, updated.GetRawText());

		return Results.Ok(new { response = response.Text });
	}
);

// --- ЗАДАНИЕ: забыть разговор ---------------------------------------------
// Удалите разговор из архива и верните 204 No Content
app.MapDelete(
	"/api/chat/{dialogId}",
	async (string dialogId, IDialogArchive archive) =>
	{
		await Task.CompletedTask;

		return Results.Problem(
			"Не реализовано",
			statusCode: StatusCodes.Status501NotImplemented
		);
	}
);

app.Run();

// Тело запроса на разговор
record ChatRequest(string DialogId, string Message);
