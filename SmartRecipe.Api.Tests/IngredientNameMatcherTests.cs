using SmartRecipe.Api.Helpers;
using Xunit;

namespace SmartRecipe.Api.Tests
{
    public class IngredientNameMatcherTests
    {
        [Theory]
        [InlineData("carrit", "carrot", true)]
        [InlineData("carrpt", "carrot", true)]
        [InlineData("carrix", "carrot", false)]
        [InlineData("carrot", "carrot", false)]
        [InlineData("aaprika", "paprika", false)]
        [InlineData("secwr", "Šećer", true)]
        public void IsSingleAdjacentKeySubstitution_ReturnsExpectedResult(
        string requested, string ingredient, bool expected)
        {
            var matcher = new IngredientNameMatcher();

            var actual = matcher.IsSingleAdjacentKeySubstitution(requested, ingredient);

            Assert.Equal(expected, actual);
        }
    }
}
