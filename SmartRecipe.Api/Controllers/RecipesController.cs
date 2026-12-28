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
        public async Task<ActionResult<IEnumerable<Recipe>>> GetRecipes()
        {
            var recipes = await _context.Recipes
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
        public async Task<ActionResult<Recipe>> CreateRecipe(RecipeDto recipeDto)
        {
            var recipe = new Recipe
            {
                Name = recipeDto.Name,
                MainIngredient = recipeDto.MainIngredient,
                SourceUrl = recipeDto.SourceUrl
            };

            _context.Recipes.Add(recipe);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetRecipe), new { id = recipe.Id }, recipe);
        }

        [HttpPut("{id}")]
        public async Task<ActionResult<Recipe>> UpdateRecipe(int id, RecipeDto recipeDto)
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

            return Ok(recipe);
        }

        [HttpDelete("{id}")]
        public async Task<ActionResult<Recipe>> DeleteRecipe(int id)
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
