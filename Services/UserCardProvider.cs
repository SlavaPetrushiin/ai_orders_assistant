using System.Text;

internal sealed class UserCardProvider : AIContextProvider
{
    private readonly ProviderSessionState<UserCard> cardState;
    private readonly IChatClient extractor;

    public UserCardProvider(IChatClient extractor)
    : base(null, null, null)
    {
        cardState = new ProviderSessionState<UserCard>(
          _ => new UserCard(),
          GetType().Name
        );
        this.extractor = extractor;
    }

    public override IReadOnlyList<string> StateKeys => [cardState.StateKey];

    public UserCard GetCard(AgentSession session) =>
      cardState.GetOrInitializeState(session);

    protected override ValueTask<AIContext> ProvideAIContextAsync(
        InvokingContext context,
        CancellationToken cancellationToken = default
    )
    {
        UserCard card = cardState.GetOrInitializeState(context.Session);
        var briefing = new StringBuilder();

        briefing.AppendLine(
            $"Пользователя зовут {card.Name}. Предпочтительное время дотсвавки {card.PreferredDeliveryTime}"
        );

        return new ValueTask<AIContext>(
            new AIContext { Instructions = briefing.ToString() }
        );
    }
}