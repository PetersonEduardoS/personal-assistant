namespace PersonalAssistant.Core.Recipes;

/// <summary>A bar recipe exactly as the venue's spec sheet gives it.</summary>
public sealed record CocktailRecipe(
    string Name,
    string Category,
    string Glass,
    string Ice,
    string Method,
    IReadOnlyList<RecipeSpec> Specs,
    string Garnish);

/// <summary>One line of the specs: an ingredient and its amount ("40ml", "2 dashes", "Top").</summary>
public sealed record RecipeSpec(string Ingredient, string Amount);
