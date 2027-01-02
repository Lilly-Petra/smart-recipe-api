using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SmartRecipe.Api.Data;
using SmartRecipe.Api.Models;
using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace SmartRecipe.Api.Tests;

public sealed class RecipesApiTests
{
    private const string RecipesPath = "/api/recipes";
    private const string OriginalSourceUrl = "https://example.test/original";
    private const string UpdatedName = "Roasted tomato soup";
    private const string UpdatedIngredient = "Tomato";

    public static TheoryData<string, bool, string?> InvalidRequiredFields => new()
    {
        { "name", false, null },
        { "name", true, string.Empty },
        { "name", true, " \t " },
        { "name", true, null },
        { "mainIngredient", false, null },
        { "mainIngredient", true, string.Empty },
        { "mainIngredient", true, " \t " },
        { "mainIngredient", true, null }
    };

    [Fact]
    public async Task GetCollection_OnFreshDatabase_ReturnsEmptyArray()
    {
        using var database = new RecipeTestDatabase();
        await using var app = await database.StartApplicationAsync();
        using var client = CreateClient(app);

        Assert.Empty(await ListAsync(client));
    }

    [Fact]
    public async Task GetCollection_WithMultipleRecipes_ReturnsAllRecipes()
    {
        using var database = new RecipeTestDatabase();
        await using var app = await database.StartApplicationAsync();
        using var client = CreateClient(app);
        var first = await CreateRecipeAsync(client, "Lentil soup");
        var second = await CreateRecipeAsync(client, "Lentil stew");

        var recipes = await ListAsync(client);

        Assert.NotEqual(first.Id, second.Id);
        Assert.Equal(new[] { first, second }.OrderBy(recipe => recipe.Id), recipes.OrderBy(recipe => recipe.Id));
    }

    [Theory]
    [InlineData("Carrot")]
    [InlineData("carrot")]
    public async Task GetCollection_WithMultipleRecipes_ReturnsAllRecipesByMainIngredient(string searchTerm)
    {
        using var database = new RecipeTestDatabase();
        await using var app = await database.StartApplicationAsync();
        using var client = CreateClient(app);
        var savedRecipe = await CreateRecipeAsync(client, "Lentil soup");
        var secondRecipe = await CreateRecipeAsync(client, "Carrot soup", "Carrot");
        var thirdRecipe = await CreateRecipeAsync(client, "Poridge", "Oats");

        await using var writeScope = app.Services.CreateAsyncScope();
        var db = writeScope.ServiceProvider.GetRequiredService<AppDbContext>();

        db.Set<RecipeIngredient>().Add(new RecipeIngredient
        {
            RecipeId = savedRecipe.Id,
            Ingredient = new Ingredient { Name = "Carrot" }
        });

        await db.SaveChangesAsync();

        using var response = await client.GetAsync($"{RecipesPath}?ingredient={searchTerm}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var recipes = await ReadJsonAsync<RecipeResponse[]>(response);

        Assert.Collection(
            recipes,
            first => Assert.Equal(secondRecipe.Id, first.Id),
            second => Assert.Equal(savedRecipe.Id, second.Id));
    }

    [Fact]
    public async Task Post_ValidRecipe_ReturnsCreatedLocationAndGetReturnsSavedRecipe()
    {
        using var database = new RecipeTestDatabase();
        await using var app = await database.StartApplicationAsync();
        using var client = CreateClient(app);

        using var response = await client.PostAsJsonAsync(RecipesPath, new
        {
            name = "Carrot salad",
            mainIngredient = "Carrot",
            sourceUrl = OriginalSourceUrl
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await ReadJsonAsync<RecipeResponse>(response);
        Assert.True(created.Id > 0);
        var expected = new RecipeResponse(created.Id, "Carrot salad", "Carrot", OriginalSourceUrl);
        Assert.Equal(expected, created);

        var location = response.Headers.Location;
        Assert.NotNull(location);
        var baseAddress = client.BaseAddress!;
        Assert.Equal(new Uri(baseAddress, RecipePath(created.Id)).AbsoluteUri,
            new Uri(baseAddress, location).AbsoluteUri, ignoreCase: true);
        using var getResponse = await client.GetAsync(location);
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        Assert.Equal(expected, await ReadJsonAsync<RecipeResponse>(getResponse));
    }

    [Theory]
    [InlineData("GET")]
    [InlineData("PUT")]
    [InlineData("DELETE")]
    public async Task Request_ForMissingRecipe_ReturnsNotFound(string method)
    {
        using var database = new RecipeTestDatabase();
        await using var app = await database.StartApplicationAsync();
        using var client = CreateClient(app);
        var existing = await CreateRecipeAsync(client);
        var missingId = checked(existing.Id + 1);
        using var request = new HttpRequestMessage(new HttpMethod(method), RecipePath(missingId));
        if (method == "PUT")
        {
            request.Content = JsonContent.Create(new { name = UpdatedName, mainIngredient = UpdatedIngredient });
        }

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(existing, Assert.Single(await ListAsync(client)));
    }

    [Theory]
    [MemberData(nameof(InvalidRequiredFields))]
    public async Task Post_InvalidRequiredField_ReturnsValidationProblemAndDoesNotInsert(
        string field, bool includeField, string? value)
    {
        using var database = new RecipeTestDatabase();
        await using var app = await database.StartApplicationAsync();
        using var client = CreateClient(app);

        using var response = await client.PostAsJsonAsync(RecipesPath, InvalidPayload(field, includeField, value));

        await AssertValidationProblemAsync(response, field);
        Assert.Empty(await ListAsync(client));
    }

    [Theory]
    [InlineData(true, "https://example.test/updated")]
    [InlineData(true, null)]
    [InlineData(false, null)]
    public async Task Put_ValidRecipe_PersistsEditsAndReplacesSourceUrl(bool includeSourceUrl, string? sourceUrl)
    {
        using var database = new RecipeTestDatabase();
        await using var app = await database.StartApplicationAsync();
        using var client = CreateClient(app);
        var existing = await CreateRecipeAsync(client);
        var path = RecipePath(existing.Id);
        object payload = includeSourceUrl
            ? new { name = UpdatedName, mainIngredient = UpdatedIngredient, sourceUrl }
            : new { name = UpdatedName, mainIngredient = UpdatedIngredient };

        using var response = await client.PutAsJsonAsync(path, payload);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var expected = new RecipeResponse(existing.Id, UpdatedName, UpdatedIngredient, sourceUrl);
        Assert.Equal(expected, await ReadJsonAsync<RecipeResponse>(response));
        Assert.Equal(expected, await GetRecipeAsync(client, existing.Id));
    }

    [Fact]
    public async Task Put_WithClientSuppliedId_UpdatesOnlyTheRecipeAtThePathId()
    {
        using var database = new RecipeTestDatabase();
        await using var app = await database.StartApplicationAsync();
        using var client = CreateClient(app);
        var target = await CreateRecipeAsync(client, "Lentil soup");
        var other = await CreateRecipeAsync(client, "Lentil stew");
        Assert.NotEqual(target.Id, other.Id);
        const string updatedSourceUrl = "https://example.test/updated";

        using var response = await client.PutAsJsonAsync(RecipePath(target.Id), new
        {
            id = other.Id,
            name = UpdatedName,
            mainIngredient = UpdatedIngredient,
            sourceUrl = updatedSourceUrl
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var expected = new RecipeResponse(target.Id, UpdatedName, UpdatedIngredient, updatedSourceUrl);
        Assert.Equal(expected, await ReadJsonAsync<RecipeResponse>(response));
        var persisted = await ListAsync(client);
        Assert.Equal(2, persisted.Length);
        Assert.Contains(expected, persisted);
        Assert.Contains(other, persisted);
    }

    [Theory]
    [MemberData(nameof(InvalidRequiredFields))]
    public async Task Put_InvalidRequiredField_ReturnsValidationProblemAndPreservesSavedRecipe(
        string field, bool includeField, string? value)
    {
        using var database = new RecipeTestDatabase();
        await using var app = await database.StartApplicationAsync();
        using var client = CreateClient(app);
        var existing = await CreateRecipeAsync(client);

        using var response = await client.PutAsJsonAsync(
            RecipePath(existing.Id), InvalidPayload(field, includeField, value));

        await AssertValidationProblemAsync(response, field);
        Assert.Equal(existing, Assert.Single(await ListAsync(client)));
    }

    [Fact]
    public async Task Delete_ExistingRecipe_ReturnsNoContentAndRemovesIt()
    {
        using var database = new RecipeTestDatabase();
        await using var app = await database.StartApplicationAsync();
        using var client = CreateClient(app);
        var existing = await CreateRecipeAsync(client);
        var path = RecipePath(existing.Id);

        using var response = await client.DeleteAsync(path);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty(await response.Content.ReadAsByteArrayAsync());
        using var getResponse = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.NotFound, getResponse.StatusCode);
        Assert.Empty(await ListAsync(client));
    }

    [Fact]
    public async Task Post_WithClientSuppliedId_ReturnsCreatedAndIgnoresBodyId()
    {
        using var database = new RecipeTestDatabase();
        await using var app = await database.StartApplicationAsync();
        using var client = CreateClient(app);
        var existing = await CreateRecipeAsync(client);
        var suppliedId = checked(existing.Id + 100);

        using var response = await client.PostAsJsonAsync(RecipesPath, new
        {
            id = suppliedId,
            name = "Carrot salad",
            mainIngredient = "Carrot"
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await ReadJsonAsync<RecipeResponse>(response);
        Assert.True(created.Id > 0);
        Assert.NotEqual(suppliedId, created.Id);
        Assert.NotEqual(existing.Id, created.Id);
        var expected = new RecipeResponse(created.Id, "Carrot salad", "Carrot", null);
        Assert.Equal(expected, created);
        Assert.Equal(expected, await GetRecipeAsync(client, created.Id));
        using var getSuppliedId = await client.GetAsync(RecipePath(suppliedId));
        Assert.Equal(HttpStatusCode.NotFound, getSuppliedId.StatusCode);
    }

    [Fact]
    public async Task Migrations_ApplyToFreshSqliteFile_AndRecipeSurvivesNewHost()
    {
        using var database = new RecipeTestDatabase();
        Assert.False(File.Exists(database.FilePath));

        RecipeResponse saved;
        await using (var firstApp = await database.StartApplicationAsync())
        {
            await using var scope = firstApp.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var knownMigrations = db.Database.GetMigrations().ToArray();
            Assert.NotEmpty(knownMigrations);
            Assert.Equal(knownMigrations, (await db.Database.GetAppliedMigrationsAsync()).ToArray());

            using var client = CreateClient(firstApp);
            saved = await CreateRecipeAsync(client);
        }

        Assert.True(File.Exists(database.FilePath));
        await using var restartedApp = await database.StartApplicationAsync();
        using var restartedClient = CreateClient(restartedApp);

        Assert.Equal(saved, await GetRecipeAsync(restartedClient, saved.Id));
    }

    [Fact]
    public async Task RecipeIngredients_CanBeSavedAndLoadedFromSqlite()
    {
        using var database = new RecipeTestDatabase();
        await using var app = await database.StartApplicationAsync();
        using var client = CreateClient(app);

        var savedRecipe = await CreateRecipeAsync(client, "Lentil soup");

        await using var writeScope = app.Services.CreateAsyncScope();
        var db = writeScope.ServiceProvider.GetRequiredService<AppDbContext>();

        db.Set<RecipeIngredient>().Add(new RecipeIngredient
        {
            RecipeId = savedRecipe.Id,
            Ingredient = new Ingredient { Name = "Carrot" }
        });

        await db.SaveChangesAsync();

        await using var readScope = app.Services.CreateAsyncScope();
        var readDb = readScope.ServiceProvider.GetRequiredService<AppDbContext>();

        var recipe = await readDb.Recipes
            .Include(r => r.RecipeIngredients)
            .ThenInclude(link => link.Ingredient)
            .SingleAsync(r => r.Id == savedRecipe.Id);

        var link = Assert.Single(recipe.RecipeIngredients);
        Assert.Equal("Carrot", link.Ingredient.Name);
    }

    private static HttpClient CreateClient(WebApplicationFactory<Program> app) => app.CreateClient(new()
    {
        BaseAddress = new Uri("https://localhost"),
        AllowAutoRedirect = false
    });

    private static string RecipePath(int id) => $"{RecipesPath}/{id}";

    private static async Task<RecipeResponse> CreateRecipeAsync(HttpClient client, string name = "Lentil soup", string mainIngredient = "Lentil")
    {
        using var response = await client.PostAsJsonAsync(RecipesPath, new
        {
            name,
            mainIngredient,
            sourceUrl = OriginalSourceUrl
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var recipe = await ReadJsonAsync<RecipeResponse>(response);
        Assert.True(recipe.Id > 0);
        Assert.Equal(new RecipeResponse(recipe.Id, name, mainIngredient, OriginalSourceUrl), recipe);
        return recipe;
    }

    private static async Task<RecipeResponse[]> ListAsync(HttpClient client)
    {
        using var response = await client.GetAsync(RecipesPath);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await ReadJsonAsync<RecipeResponse[]>(response);
    }

    private static async Task<RecipeResponse> GetRecipeAsync(HttpClient client, int id)
    {
        using var response = await client.GetAsync(RecipePath(id));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await ReadJsonAsync<RecipeResponse>(response);
    }

    private static Dictionary<string, string?> InvalidPayload(string field, bool includeField, string? value)
    {
        var payload = new Dictionary<string, string?>
        {
            ["name"] = UpdatedName,
            ["mainIngredient"] = UpdatedIngredient,
            ["sourceUrl"] = "https://example.test/rejected"
        };

        if (includeField)
        {
            payload[field] = value;
        }
        else
        {
            payload.Remove(field);
        }

        return payload;
    }

    private static async Task AssertValidationProblemAsync(HttpResponseMessage response, string field)
    {
        var problem = await ReadValidationProblemAsync(response);
        var error = Assert.Single(problem.Errors);
        Assert.Equal(field, error.Key, ignoreCase: true);
        Assert.NotEmpty(error.Value);
        Assert.All(error.Value, message => Assert.False(string.IsNullOrWhiteSpace(message)));
    }

    private static async Task<ValidationProblemDetails> ReadValidationProblemAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await ReadJsonAsync<ValidationProblemDetails>(response);
        Assert.Equal((int)HttpStatusCode.BadRequest, problem.Status);
        return problem;
    }

    private static async Task<T> ReadJsonAsync<T>(HttpResponseMessage response) where T : class =>
        Assert.IsType<T>(await response.Content.ReadFromJsonAsync<T>());

    private sealed record RecipeResponse(int Id, string Name, string MainIngredient, string? SourceUrl);
}
