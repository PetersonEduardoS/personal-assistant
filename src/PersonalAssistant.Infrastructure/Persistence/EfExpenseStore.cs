using Microsoft.EntityFrameworkCore;
using PersonalAssistant.Core.Expenses;

namespace PersonalAssistant.Infrastructure.Persistence;

public sealed class EfExpenseStore(AssistantDbContext context, TimeProvider timeProvider) : IExpenseStore
{
    public async Task<Expense> AddAsync(
        string phoneNumber, DateOnly date, decimal amount, string description, string category,
        CancellationToken cancellationToken = default)
    {
        var entry = new ExpenseEntry
        {
            PhoneNumber = phoneNumber,
            Date = date,
            Amount = amount,
            Description = description,
            Category = category,
            CreatedAtUtc = timeProvider.GetUtcNow().UtcDateTime
        };

        context.Expenses.Add(entry);
        await context.SaveChangesAsync(cancellationToken);

        return ToExpense(entry);
    }

    public async Task<IReadOnlyList<Expense>> ListAsync(
        string phoneNumber, DateOnly fromDate, DateOnly toDate, CancellationToken cancellationToken = default)
    {
        var entries = await context.Expenses
            .AsNoTracking()
            .Where(entry => entry.PhoneNumber == phoneNumber && entry.Date >= fromDate && entry.Date <= toDate)
            .OrderBy(entry => entry.Date)
            .ThenBy(entry => entry.Id)
            .ToListAsync(cancellationToken);

        return entries.Select(ToExpense).ToList();
    }

    public async Task<Expense?> DeleteAsync(string phoneNumber, long expenseId, CancellationToken cancellationToken = default)
    {
        var entry = await context.Expenses
            .SingleOrDefaultAsync(expense => expense.Id == expenseId && expense.PhoneNumber == phoneNumber, cancellationToken);

        if (entry is null)
        {
            return null;
        }

        context.Expenses.Remove(entry);
        await context.SaveChangesAsync(cancellationToken);

        return ToExpense(entry);
    }

    private static Expense ToExpense(ExpenseEntry entry) =>
        new(entry.Id, entry.Date, entry.Amount, entry.Description, entry.Category);
}
