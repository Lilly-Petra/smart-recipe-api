# Smart Recipe API

A .NET portfolio project for building a smart recipe-management API.

The long-term goal is to import a recipe from a public web-page URL, extract the relevant content, use AI to normalize it into structured data, validate the result, and store it in a database.

## Current implementation

- ASP.NET Core Web API targeting .NET 10
- Asynchronous recipe CRUD using Entity Framework Core and SQLite
- Recipe fields: server-generated Id, Name, MainIngredient, and optional SourceUrl
- Separate create/update request DTOs; client-supplied Id is not used
- Consistent required-field validation for Name and MainIngredient (including whitespace)
- xUnit HTTP integration tests with isolated SQLite databases
- Manual endpoint examples in SmartRecipe.Api.http

SQLite stores recipes persistently, unlike the earlier in-memory implementation. The default connection string is `Data Source=smartrecipe.db`; this relative path is resolved from the application's working directory.

## Endpoints and request contract

| Method | Endpoint | Success | Missing recipe |
| --- | --- | --- | --- |
| GET | `/api/recipes` | 200 with an array (possibly empty) | N/A |
| GET | `/api/recipes/{id}` | 200 with a recipe | 404 |
| POST | `/api/recipes` | 201 with a recipe and Location header | N/A |
| PUT | `/api/recipes/{id}` | 200 with the updated recipe | 404 |
| DELETE | `/api/recipes/{id}` | 204 with no body | 404 |

POST and PUT accept:

```json
{
  "name": "Vegetable Curry",
  "mainIngredient": "Chickpeas",
  "sourceUrl": "https://example.com/recipes/vegetable-curry"
}
```

Name and MainIngredient must be nonblank. Invalid request fields return HTTP 400 with validation problem details. Failed validation does not change stored recipes.

SourceUrl is optional editable recipe data. POST may set it. PUT replaces the editable fields; a null or omitted SourceUrl clears it. URL-format validation and fetching the URL are not part of the current API. The database entity is not the input contract: sending an Id does not select a database ID or change a recipe's identity.

## Build and automated tests

From the solution directory, with the .NET 10 SDK installed:

```text
dotnet restore SmartRecipe.Api.slnx
dotnet build SmartRecipe.Api.slnx --no-restore
dotnet test SmartRecipe.Api.slnx --no-build
```

The tests exercise the HTTP pipeline and real SQLite through a test host. They create independent temporary database files, apply the EF Core migrations, and clean up their files after disposal. They never use the development smartrecipe.db. Persistence is also checked across separate application instances using the same temporary database.

Tests cover CRUD status codes, response data, Location, persisted changes, missing recipes, invalid required fields, ignored client IDs, SourceUrl changes/clearing, and migration initialization. Tests must not rely on fixed generated IDs, test ordering, an external service, or AI.

## Run locally

1. Open SmartRecipe.Api.slnx in Visual Studio with .NET 10 support.
2. Initialize/update the local development database using the EF Core migrations before first use. From the solution directory, enter the application directory so the relative database path is consistent:

   ```text
   cd SmartRecipe.Api
   dotnet ef database update
   ```

   This command requires the dotnet-ef tool compatible with the project's EF Core 10 packages. Unlike automated tests, this command intentionally changes the development database; back up any data you need before applying migrations. The application does not automatically apply migrations on startup.
3. Select the `https` launch profile in Visual Studio and run with F5, or from the application directory used in step 2:

   ```text
   dotnet run --launch-profile https
   ```
4. Use SmartRecipe.Api.http, which targets https://localhost:7202 from the `https` profile. If your local development certificate is not trusted, `dotnet dev-certs https --trust` can install/trust it with your approval; automated tests do not require that machine-level change. Create a recipe, then set its RecipeId variable from the returned Id before running get/update/delete requests. Deletion is destructive; use the recipe created for this manual check.

## Development rules

- Prefer clear names, focused methods, and the simplest adequate design. Add layers only for a concrete responsibility, not for anticipated complexity.
- Keep HTTP input DTOs separate from database entities and enforce the same field rules on create and update.
- Remove dead code and misleading comments. Do not mix unrelated cleanup with behavior changes.
- Test meaningful observable behavior through status codes, response bodies, and persisted effects. Add unit tests where isolated logic warrants them, not abstractions just to enable mocking.
- Every bug fix gets a regression test. No arbitrary coverage percentage substitutes for relevant assertions.
- Tests use isolated SQLite databases, register cleanup before setup can fail, and verify cleanup. Never run tests against a developer's database.
- Keep README and HTTP examples aligned with behavior.
- Before declaring a change complete: build, run the relevant automated tests, review the changes, and report any remaining failures or limitations.

## Planned smart import flow

```text
Recipe URL
-> Read public recipe-page data
-> Extract recipe information
-> AI normalizes data into a structured recipe
-> Validate the result
-> Save the recipe to a database
```

Planned, not implemented:

- Full ingredients, preparation steps, servings, and cooking time
- Import metadata beyond the editable SourceUrl
- POST /api/recipes/import
- Public recipe-page extraction and AI-assisted normalization

The future AI import should preserve the original source URL and use AI to structure extracted information, not invent recipe data.
