namespace PersonalAssistant.Infrastructure.Persistence;

/// <summary>A stored expense of one person, in euros.</summary>
public sealed class ExpenseEntry
{
    public long Id { get; set; }

    public string PhoneNumber { get; set; } = string.Empty;

    public DateOnly Date { get; set; }

    public decimal Amount { get; set; }

    public string Description { get; set; } = string.Empty;

    public string Category { get; set; } = string.Empty;

    public DateTime CreatedAtUtc { get; set; }
}
