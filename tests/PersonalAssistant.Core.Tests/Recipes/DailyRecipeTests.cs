using PersonalAssistant.Core.Recipes;

namespace PersonalAssistant.Core.Tests.Recipes;

public class DailyRecipeTests
{
    private static readonly DateOnly Monday = new(2026, 12, 21);

    public static CocktailRecipe Recipe(string name) => new(
        name, "Rum", "V Tumbler", "Cubes", "Shaken",
        [new RecipeSpec("Kraken", "40ml"), new RecipeSpec("Cointreau", "15ml")],
        "Lemon Wheel");

    [Fact]
    public void Pick_ReturnsNull_WhenThereAreNoRecipes()
    {
        Assert.Null(DailyRecipe.Pick([], Monday));
    }

    [Fact]
    public void Pick_GoesThroughEveryRecipe_BeforeRepeating()
    {
        CocktailRecipe[] recipes = [Recipe("A"), Recipe("B"), Recipe("C")];

        var firstRound = Enumerable.Range(0, 3).Select(day => DailyRecipe.Pick(recipes, Monday.AddDays(day))!.Name);

        Assert.Equal(new[] { "A", "B", "C" }, firstRound.Order());
        Assert.Equal(DailyRecipe.Pick(recipes, Monday), DailyRecipe.Pick(recipes, Monday.AddDays(3)));
    }

    [Fact]
    public void Format_WritesTheRecipeForWhatsApp_ExactlyAsGiven()
    {
        var text = DailyRecipe.Format(Recipe("Cherry Sour"));

        Assert.Equal(
            "🍸 *Receita do dia: Cherry Sour* (Rum)\n" +
            "Copo: V Tumbler | Gelo: Cubes | Método: Shaken\n" +
            "• Kraken: 40ml\n" +
            "• Cointreau: 15ml\n" +
            "Guarnição: Lemon Wheel",
            text);
    }
}
