using System.ComponentModel.DataAnnotations;

namespace SmartRecipe.Api.Models
{
    public class Recipe
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string MainIngredient { get; set; } = string.Empty;
        public ICollection<RecipeIngredient> RecipeIngredients { get; set; } = new List<RecipeIngredient>();
        public string? SourceUrl { get; set; }
    }

    public class RecipeDto
    {
        [Required]
        public string Name { get; set; } = string.Empty;
        [Required]
        public string MainIngredient { get; set; } = string.Empty;
        public string? SourceUrl { get; set; }
    }

    public class RecipeResponseDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string MainIngredient { get; set; } = string.Empty;
        public string? SourceUrl { get; set; }
    }
}
