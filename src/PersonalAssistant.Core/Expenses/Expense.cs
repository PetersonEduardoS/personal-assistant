namespace PersonalAssistant.Core.Expenses;

/// <summary>Something the person said they paid, in euros.</summary>
public sealed record Expense(long Id, DateOnly Date, decimal Amount, string Description, string Category)
{
    public const int MaxDescriptionLength = 100;

    public const decimal MaxAmount = 100_000;

    public static readonly IReadOnlyList<string> Categories =
        ["mercado", "restaurante", "transporte", "casa", "saúde", "estudos", "compras", "lazer", "outros"];
}
