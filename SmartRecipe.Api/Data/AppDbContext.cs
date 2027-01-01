using Microsoft.EntityFrameworkCore;
using SmartRecipe.Api.Models;

namespace SmartRecipe.Api.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Recipe>();
            modelBuilder.Entity<Ingredient>();
            modelBuilder.Entity<RecipeIngredient>()
                .HasKey(ri => new { ri.RecipeId, ri.IngredientId });
        }

        public DbSet<Recipe> Recipes => Set<Recipe>();
    }
}
