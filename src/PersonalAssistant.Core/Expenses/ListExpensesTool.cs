using System.Text;
using System.Text.Json;
using PersonalAssistant.Core.Appointments;
using PersonalAssistant.Core.Assistant;
using PersonalAssistant.Core.Shopping;

namespace PersonalAssistant.Core.Expenses;

internal sealed class ListExpensesTool(
    IExpenseStore store, string phoneNumber, TimeProvider clock, TimeZoneInfo timeZone) : IAssistantTool
{
    public const int MaxListed = 40;

    public string Name => "list_expenses";

    public string Description =>
        "Mostra quanto a pessoa gastou num período: total, total por categoria e cada gasto. " +
        "Use para \"quanto gastei esse mês?\" e para achar o id de um gasto. Sem datas, usa o mês atual. " +
        "Use os totais como estão, sem somar de novo.";

    public string InputSchema => """
        {
          "type": "object",
          "properties": {
            "from_date": { "type": "string", "description": "Primeiro dia, AAAA-MM-DD" },
            "to_date": { "type": "string", "description": "Último dia (incluído), AAAA-MM-DD" }
          }
        }
        """;

    public async Task<string> ExecuteAsync(JsonElement input, CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(AppointmentText.LocalNow(clock, timeZone));
        var fromText = AppointmentText.GetOptionalString(input, "from_date");
        var toText = AppointmentText.GetOptionalString(input, "to_date");
        var fromDate = fromText is null ? new DateOnly(today.Year, today.Month, 1) : AppointmentText.ParseDate(fromText, "from_date");
        var toDate = toText is null ? fromDate.AddMonths(1).AddDays(-1) : AppointmentText.ParseDate(toText, "to_date");

        if (toDate < fromDate)
        {
            throw new AssistantToolException("O campo to_date não pode ser antes de from_date.");
        }

        var period = $"{Money.ShortDate(fromDate)} a {Money.ShortDate(toDate)}";
        var expenses = await store.ListAsync(phoneNumber, fromDate, toDate, cancellationToken);

        if (expenses.Count == 0)
        {
            return $"Nenhum gasto anotado de {period}.";
        }

        var result = new StringBuilder(
            $"Gastos anotados de {period}.\nTotal: {Money.Format(expenses.Sum(expense => expense.Amount))}\n\nPor categoria:");

        foreach (var category in expenses
            .GroupBy(expense => expense.Category, expense => expense.Amount)
            .Select(group => (Name: group.Key, Total: group.Sum()))
            .OrderByDescending(group => group.Total))
        {
            result.Append($"\n- {category.Name}: {Money.Format(category.Total)}");
        }

        result.Append(expenses.Count > MaxListed ? $"\n\nOs {MaxListed} mais recentes:" : "\n\nCada gasto:");

        foreach (var expense in expenses.TakeLast(MaxListed))
        {
            result.Append($"\n- {ExpenseText.Describe(expense)}");
        }

        return result.ToString();
    }
}
