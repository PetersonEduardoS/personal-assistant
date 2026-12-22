using PersonalAssistant.Core.Users;

namespace PersonalAssistant.Core.Recipes;

/// <summary>The recipes a user is learning for work.</summary>
public interface IRecipeSource
{
    /// <summary>
    /// The user's recipes in a fixed order. Empty when none are configured or they cannot be read,
    /// so a broken recipe file never stops the morning brief.
    /// </summary>
    Task<IReadOnlyList<CocktailRecipe>> GetAllAsync(UserProfile user, CancellationToken cancellationToken = default);
}
