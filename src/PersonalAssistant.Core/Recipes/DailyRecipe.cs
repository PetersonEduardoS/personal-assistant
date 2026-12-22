using System.Text;

namespace PersonalAssistant.Core.Recipes;

/// <summary>
/// One recipe a day to study. The date picks it, so every recipe comes up once before any repeats.
/// The text is built here, not by the assistant, so the amounts reach the user exactly as written.
/// </summary>
public static class DailyRecipe
{
    public static CocktailRecipe? Pick(IReadOnlyList<CocktailRecipe> recipes, DateOnly date) =>
        recipes.Count == 0 ? null : recipes[date.DayNumber % recipes.Count];

    public static string Format(CocktailRecipe recipe)
    {
        var text = new StringBuilder();
        text.Append($"🍸 *Receita do dia: {recipe.Name}* ({recipe.Category})\n");
        text.Append($"Copo: {recipe.Glass} | Gelo: {recipe.Ice} | Método: {recipe.Method}\n");

        foreach (var spec in recipe.Specs)
        {
            text.Append($"• {spec.Ingredient}: {spec.Amount}\n");
        }

        text.Append($"Guarnição: {recipe.Garnish}");

        return text.ToString();
    }
}
