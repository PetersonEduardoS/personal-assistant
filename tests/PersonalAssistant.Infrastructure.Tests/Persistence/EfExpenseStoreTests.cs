using PersonalAssistant.Core.Expenses;
using PersonalAssistant.Infrastructure.Persistence;

namespace PersonalAssistant.Infrastructure.Tests.Persistence;

public sealed class EfExpenseStoreTests : IDisposable
{
    private const string Ray = "353800000003";
    private const string Other = "353800000001";
    private static readonly DateOnly Day = new(2026, 12, 29);

    private readonly SqliteTestDatabase _database = new();
    private readonly FixedTimeProvider _clock = new(new DateTimeOffset(2026, 12, 29, 10, 0, 0, TimeSpan.Zero));

    public void Dispose() => _database.Dispose();

    [Fact]
    public async Task ListsThePeriodInOrder_AndKeepsEachPersonsExpensesPrivate()
    {
        await using var context = _database.CreateContext();
        var store = new EfExpenseStore(context, _clock);
        var lunch = await store.AddAsync(Ray, Day, 12.35m, "Almoço", "restaurante");
        var bus = await store.AddAsync(Ray, Day.AddDays(-1), 2m, "Ônibus", "transporte");
        await store.AddAsync(Ray, Day.AddMonths(-1), 50m, "Antigo", "outros");
        await store.AddAsync(Other, Day, 99m, "De outra pessoa", "outros");

        Assert.Equal([bus, lunch], await store.ListAsync(Ray, Day.AddDays(-1), Day));
        Assert.Equal(12.35m, lunch.Amount);

        Assert.Null(await store.DeleteAsync(Other, lunch.Id));
        Assert.Equal(lunch, await store.DeleteAsync(Ray, lunch.Id));
        Assert.Equal<Expense>([bus], await store.ListAsync(Ray, Day.AddDays(-1), Day));
    }
}
