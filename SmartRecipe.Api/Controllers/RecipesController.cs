using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartRecipe.Api.Data;
//using SmartRecipe.Api.Helpers;
using SmartRecipe.Api.Models;

namespace SmartRecipe.Api.Controllers
{

    [ApiController]
    [Route("api/[controller]")]
    public class RecipesController : ControllerBase
    {
        private readonly AppDbContext _context;
        public RecipesController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<RecipeResponseDto>>> GetRecipes([FromQuery] string? ingredient)
        {
            IQueryable<Recipe> recipesQuery = _context.Recipes;

            if (!string.IsNullOrEmpty(ingredient))
            {
                recipesQuery = recipesQuery
                    .Where(r => EF.Functions.Collate(r.MainIngredient, "NOCASE") == ingredient ||
                        r.RecipeIngredients.Any(link => EF.Functions.Collate(link.Ingredient.Name, "NOCASE") == ingredient))
                    .OrderByDescending(r => EF.Functions.Collate(r.MainIngredient, "NOCASE") == ingredient);
            }

            var recipes = await recipesQuery.Select(r => new RecipeResponseDto
            {
                Id = r.Id,
                Name = r.Name,
                MainIngredient = r.MainIngredient,
                SourceUrl = r.SourceUrl
            })
                .AsNoTracking()
                .ToListAsync();

            return Ok(recipes);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<RecipeResponseDto>> GetRecipe(int id)
        {
            var recipe = await _context.Recipes
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.Id == id);

            if (recipe is null)
            {
                return NotFound();
            }

            var recipeDto = new RecipeResponseDto
            {
                Id = recipe.Id,
                Name = recipe.Name,
                MainIngredient = recipe.MainIngredient,
                SourceUrl = recipe.SourceUrl
            };

            return Ok(recipeDto);
        }

        [HttpPost]
        public async Task<ActionResult<RecipeResponseDto>> CreateRecipe(RecipeDto recipeDto)
        {
            var recipe = new Recipe
            {
                Name = recipeDto.Name,
                MainIngredient = recipeDto.MainIngredient,
                SourceUrl = recipeDto.SourceUrl
            };

            _context.Recipes.Add(recipe);
            await _context.SaveChangesAsync();

            var recipeResponseDto = new RecipeResponseDto
            {
                Id = recipe.Id,
                Name = recipe.Name,
                MainIngredient = recipe.MainIngredient,
                SourceUrl = recipe.SourceUrl
            };

            return CreatedAtAction(nameof(GetRecipe), new { id = recipe.Id }, recipeResponseDto);
        }

        [HttpPut("{id}")]
        public async Task<ActionResult<RecipeResponseDto>> UpdateRecipe(int id, RecipeDto recipeDto)
        {
            // in a real application, you would update the recipe in a database here.
            var recipe = await _context.Recipes.FirstOrDefaultAsync(r => r.Id == id);

            if (recipe is null)
            {
                return NotFound();
            }

            recipe.Name = recipeDto.Name;
            recipe.MainIngredient = recipeDto.MainIngredient;
            recipe.SourceUrl = recipeDto.SourceUrl;

            _context.Recipes.Update(recipe);
            await _context.SaveChangesAsync();

            var recipeResponseDto = new RecipeResponseDto
            {
                Id = recipe.Id,
                Name = recipe.Name,
                MainIngredient = recipe.MainIngredient,
                SourceUrl = recipe.SourceUrl
            };

            return Ok(recipeResponseDto);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteRecipe(int id)
        {
            var recipe = await _context.Recipes.FirstOrDefaultAsync(r => r.Id == id);

            if (recipe is null)
            {
                return NotFound();
            }

            _context.Recipes.Remove(recipe);
            await _context.SaveChangesAsync();

            return NoContent();
        }
    }
}
