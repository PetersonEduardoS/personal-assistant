using System.Text.Json;
using PersonalAssistant.Core.Assistant;

namespace PersonalAssistant.Core.Expenses;

internal sealed class DeleteExpenseTool(IExpenseStore store, string phoneNumber) : IAssistantTool
{
    public string Name => "delete_expense";

    public string Description =>
        "Apaga um gasto da pessoa pelo id. Para corrigir um gasto, apague e anote de novo. " +
        "Os ids aparecem em list_expenses; nunca chute o id.";

    public string InputSchema => """
        {
          "type": "object",
          "properties": {
            "expense_id": { "type": "integer", "description": "O id do gasto" }
          },
          "required": ["expense_id"]
        }
        """;

    public async Task<string> ExecuteAsync(JsonElement input, CancellationToken cancellationToken = default)
    {
        if (input.ValueKind != JsonValueKind.Object
            || !input.TryGetProperty("expense_id", out var value)
            || value.ValueKind != JsonValueKind.Number
            || !value.TryGetInt64(out var expenseId))
        {
            throw new AssistantToolException("Falta o campo expense_id, que deve ser um número.");
        }

        var deleted = await store.DeleteAsync(phoneNumber, expenseId, cancellationToken)
            ?? throw new AssistantToolException(
                $"Não existe gasto com o id {expenseId} para esta pessoa. Use list_expenses para ver os ids.");

        return $"Apagado: {ExpenseText.Describe(deleted)}.";
    }
}
