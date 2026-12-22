using System.Text.Json;
using Microsoft.Extensions.Logging;
using PersonalAssistant.Core.Recipes;
using PersonalAssistant.Core.Users;

namespace PersonalAssistant.Infrastructure.Users;

/// <summary>
/// Reads the user's private recipe file (kept on the volume, never in the repository).
/// A missing or malformed file is logged and gives no recipes, so the brief still goes out.
/// </summary>
public sealed class JsonFileRecipeSource(ILogger<JsonFileRecipeSource> logger) : IRecipeSource
{
    private static readonly JsonSerializerOptions Options = new() { PropertyNameCaseInsensitive = true };

    public async Task<IReadOnlyList<CocktailRecipe>> GetAllAsync(UserProfile user, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(user.RecipesFilePath)) return [];

        try
        {
            await using var stream = File.OpenRead(user.RecipesFilePath);
            var recipes = await JsonSerializer.DeserializeAsync<List<CocktailRecipe>>(stream, Options, cancellationToken) ?? [];

            if (!recipes.All(IsComplete))
            {
                throw new JsonException("A recipe is missing its name, details or specs.");
            }

            return recipes;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            logger.LogWarning("The recipe file for {User} could not be read ({Error}).", user.Name, exception.GetType().Name);
            return [];
        }
    }

    private static bool IsComplete(CocktailRecipe? recipe) =>
        recipe is not null &&
        new[] { recipe.Name, recipe.Category, recipe.Glass, recipe.Ice, recipe.Method, recipe.Garnish }
            .All(value => !string.IsNullOrWhiteSpace(value)) &&
        recipe.Specs is { Count: > 0 } &&
        recipe.Specs.All(spec => spec is not null &&
            !string.IsNullOrWhiteSpace(spec.Ingredient) && !string.IsNullOrWhiteSpace(spec.Amount));
}
