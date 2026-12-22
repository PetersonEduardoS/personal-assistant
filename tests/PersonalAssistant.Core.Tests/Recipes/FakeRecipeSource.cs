using PersonalAssistant.Core.Recipes;
using PersonalAssistant.Core.Users;

namespace PersonalAssistant.Core.Tests.Recipes;

internal sealed class FakeRecipeSource(params CocktailRecipe[] recipes) : IRecipeSource
{
    public Task<IReadOnlyList<CocktailRecipe>> GetAllAsync(UserProfile user, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<CocktailRecipe>>(recipes);
}
