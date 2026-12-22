using Microsoft.Extensions.Logging.Abstractions;
using PersonalAssistant.Core.Users;
using PersonalAssistant.Infrastructure.Users;

namespace PersonalAssistant.Infrastructure.Tests.Users;

public sealed class JsonFileRecipeSourceTests : IDisposable
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), $"recipes-{Guid.NewGuid():N}.json");
    private readonly JsonFileRecipeSource _source = new(NullLogger<JsonFileRecipeSource>.Instance);
    public void Dispose() => File.Delete(_path);

    [Fact]
    public async Task GetAllAsync_NoConfigurationReturnsNoRecipes()
    {
        Assert.Empty(await _source.GetAllAsync(new UserProfile()));
    }

    [Fact]
    public async Task GetAllAsync_MissingFileReturnsNoRecipes()
    {
        Assert.Empty(await _source.GetAllAsync(new UserProfile { RecipesFilePath = _path }));
    }

    [Fact]
    public async Task GetAllAsync_MalformedFileReturnsNoRecipes()
    {
        await File.WriteAllTextAsync(_path, "[ { \"name\": ");

        Assert.Empty(await _source.GetAllAsync(new UserProfile { RecipesFilePath = _path }));
    }

    [Fact]
    public async Task GetAllAsync_RecipeWithoutSpecsReturnsNoRecipes()
    {
        await File.WriteAllTextAsync(_path, """
            [ { "name": "Paloma", "category": "Tequila", "glass": "Highball", "ice": "Cubes",
                "method": "Build and top", "specs": [], "garnish": "Grapefruit" } ]
            """);

        Assert.Empty(await _source.GetAllAsync(new UserProfile { RecipesFilePath = _path }));
    }

    [Fact]
    public async Task GetAllAsync_ReadsTheRecipesInOrder()
    {
        await File.WriteAllTextAsync(_path, """
            [
              { "name": "Paloma", "category": "Tequila", "glass": "Highball", "ice": "Cubes", "method": "Build and top",
                "specs": [ { "ingredient": "Tequila", "amount": "40ml" }, { "ingredient": "Grapefruit Soda", "amount": "Top" } ],
                "garnish": "Salt Rim / Grapefruit" },
              { "name": "Bronco", "category": "Whiskey", "glass": "Old Fashioned", "ice": "Block", "method": "Shaken",
                "specs": [ { "ingredient": "Roe & Co", "amount": "40ml" } ], "garnish": "Black Pepper" }
            ]
            """);

        var recipes = await _source.GetAllAsync(new UserProfile { RecipesFilePath = _path });

        Assert.Equal(new[] { "Paloma", "Bronco" }, recipes.Select(recipe => recipe.Name));
        Assert.Equal("Top", recipes[0].Specs[1].Amount);
        Assert.Equal("Salt Rim / Grapefruit", recipes[0].Garnish);
    }
}
