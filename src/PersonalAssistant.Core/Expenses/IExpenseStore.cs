namespace PersonalAssistant.Core.Expenses;

/// <summary>Keeps each person's own expenses. Nobody else sees them.</summary>
public interface IExpenseStore
{
    Task<Expense> AddAsync(
        string phoneNumber, DateOnly date, decimal amount, string description, string category,
        CancellationToken cancellationToken = default);

    /// <summary>The expenses of the period, oldest first.</summary>
    Task<IReadOnlyList<Expense>> ListAsync(
        string phoneNumber, DateOnly fromDate, DateOnly toDate, CancellationToken cancellationToken = default);

    /// <summary>Removes an expense and returns it, or null when this person has none with that id.</summary>
    Task<Expense?> DeleteAsync(string phoneNumber, long expenseId, CancellationToken cancellationToken = default);
}
