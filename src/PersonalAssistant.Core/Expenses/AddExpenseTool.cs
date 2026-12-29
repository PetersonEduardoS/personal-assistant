using System.Text.Json;
using PersonalAssistant.Core.Appointments;
using PersonalAssistant.Core.Assistant;
using PersonalAssistant.Core.Shopping;

namespace PersonalAssistant.Core.Expenses;

internal sealed class AddExpenseTool(
    IExpenseStore store, string phoneNumber, TimeProvider clock, TimeZoneInfo timeZone) : IAssistantTool
{
    public string Name => "add_expense";

    public string Description =>
        "Anota um gasto da pessoa em euros, como \"gastei 32 euros no mercado\". Uma chamada por gasto. " +
        "Use só com valor claro; se faltar ou houver dúvida, pergunte e não chute. Se o valor estiver em outra moeda, " +
        "pergunte quanto foi em euros. Na foto de um recibo, use o TOTAL. Sem data, vale hoje. " +
        "Escolha a categoria mais próxima. Depois confirme em uma frase curta.";

    public string InputSchema => $$"""
        {
          "type": "object",
          "properties": {
            "amount": { "type": "number", "description": "Valor em euros, por exemplo 32.50" },
            "description": { "type": "string", "description": "Curta, por exemplo Lidl ou Ônibus" },
            "category": { "type": "string", "enum": {{JsonSerializer.Serialize(Expense.Categories)}} },
            "date": { "type": "string", "description": "Dia do gasto, AAAA-MM-DD" }
          },
          "required": ["amount", "description", "category"]
        }
        """;

    public async Task<string> ExecuteAsync(JsonElement input, CancellationToken cancellationToken = default)
    {
        var description = AppointmentText.GetRequiredString(input, "description").Trim();
        var category = AppointmentText.GetRequiredString(input, "category");
        var today = DateOnly.FromDateTime(AppointmentText.LocalNow(clock, timeZone));
        var dateText = AppointmentText.GetOptionalString(input, "date");
        var date = dateText is null ? today : AppointmentText.ParseDate(dateText, "date");

        if (!input.TryGetProperty("amount", out var value)
            || value.ValueKind != JsonValueKind.Number
            || !value.TryGetDecimal(out var amount)
            || (amount = Math.Round(amount, 2, MidpointRounding.AwayFromZero)) is <= 0 or > Expense.MaxAmount)
        {
            throw new AssistantToolException("O campo amount deve ser um valor em euros maior que zero.");
        }

        if (description.Length is 0 or > Expense.MaxDescriptionLength)
        {
            throw new AssistantToolException(
                $"A descrição precisa ter entre 1 e {Expense.MaxDescriptionLength} caracteres.");
        }

        if (!Expense.Categories.Contains(category))
        {
            throw new AssistantToolException($"A categoria deve ser uma destas: {string.Join(", ", Expense.Categories)}.");
        }

        if (date > today)
        {
            throw new AssistantToolException("A data do gasto está no futuro. Confirme o dia com a pessoa.");
        }

        var saved = await store.AddAsync(phoneNumber, date, amount, description, category, cancellationToken);

        return $"Anotado: {ExpenseText.Describe(saved)}.";
    }
}

internal static class ExpenseText
{
    public static string Describe(Expense expense) =>
        $"{Money.ShortDate(expense.Date)} {expense.Description}: {Money.Format(expense.Amount)} " +
        $"({expense.Category}) (id {expense.Id})";
}
