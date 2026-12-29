using System.Text.Json;
using PersonalAssistant.Core.Assistant;
using PersonalAssistant.Core.Tests.Messaging;
using PersonalAssistant.Core.Users;

namespace PersonalAssistant.Core.Tests.Expenses;

public class ExpenseToolsTests
{
    private static readonly UserProfile Ray = new() { PhoneNumber = "353800000003", Name = "Ray", TrackExpenses = true };

    private readonly FakeExpenseStore _store = new();

    [Fact]
    public async Task AddsExpenses_AndSumsThemByCategory()
    {
        Assert.Equal("Anotado: 29/12 Lidl: €32,00 (mercado) (id 1).",
            await Run("add_expense", """{ "amount": 32, "description": "Lidl", "category": "mercado" }"""));
        await Run("add_expense", """{ "amount": 2.5, "description": "Ônibus", "category": "transporte", "date": "2026-12-28" }""");
        await Run("add_expense", """{ "amount": 10.10, "description": "Tesco", "category": "mercado" }""");

        var summary = await Run("list_expenses", "{}");

        Assert.Contains("Total: €44,60", summary);
        Assert.Contains("- mercado: €42,10\n- transporte: €2,50", summary);
        Assert.Contains("- 28/12 Ônibus: €2,50 (transporte) (id 2)", summary);

        await Run("delete_expense", """{ "expense_id": 1 }""");
        Assert.Contains("Total: €12,60", await Run("list_expenses", "{}"));
    }

    [Theory]
    [InlineData("""{ "amount": 0, "description": "Lidl", "category": "mercado" }""")]
    [InlineData("""{ "amount": 0.001, "description": "Lidl", "category": "mercado" }""")]
    [InlineData("""{ "amount": -5, "description": "Lidl", "category": "mercado" }""")]
    [InlineData("""{ "amount": "32", "description": "Lidl", "category": "mercado" }""")]
    [InlineData("""{ "description": "Lidl", "category": "mercado" }""")]
    [InlineData("""{ "amount": 5, "description": "Lidl", "category": "inventada" }""")]
    [InlineData("""{ "amount": 5, "description": "Lidl", "category": "mercado", "date": "2026-12-30" }""")]
    public async Task RejectsWrongValues_WithoutSaving(string input)
    {
        await Assert.ThrowsAsync<AssistantToolException>(() => Run("add_expense", input));
        Assert.Empty(_store.Expenses);
    }

    [Fact]
    public void AreOnlyOffered_WhenTurnedOnForThePerson() =>
        Assert.DoesNotContain(
            Tools(new UserProfile { PhoneNumber = "353800000001", Name = "Eduardo" }),
            tool => tool.Name.EndsWith("_expense") || tool.Name == "list_expenses");

    private async Task<string> Run(string name, string input)
    {
        using var document = JsonDocument.Parse(input);

        return await Tools(Ray).Single(tool => tool.Name == name).ExecuteAsync(document.RootElement);
    }

    private IReadOnlyList<IAssistantTool> Tools(UserProfile user) =>
        new AssistantToolFactory(
            new FakeAppointmentStore(), new FakeWorkScheduleProvider(), new FakeDeadlineProvider(),
            new FixedTimeProvider(DateTimeOffset.Parse("2026-12-29T10:00:00Z")),
            TimeZoneInfo.FindSystemTimeZoneById("Europe/Dublin"), new FakeNoteStore(), new FakeEmailInbox(),
            new FakeMorningBriefPreferenceStore(), new FakeShoppingListStore(), TestHousehold.Notifier(),
            new FakeReceiptStore(), new FakePersonalCalendar(), _store).CreateFor(user);
}
