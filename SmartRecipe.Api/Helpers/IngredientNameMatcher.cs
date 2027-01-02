namespace SmartRecipe.Api.Helpers
{
    public class IngredientNameMatcher
    {
        public bool IsSingleAdjacentKeySubstitution(string requested, string ingredient)
        {
            requested = NormalizeString(requested);
            ingredient = NormalizeString(ingredient);

            if (requested.Length != ingredient.Length)
                return false;

            int swapCount = 0;
            for (int i = 0; i < requested.Length; i++)
            {
                char typed = requested[i];
                char expected = ingredient[i];

                if (typed == expected)
                    continue;

                if (swapCount == 1 || !AreAdjacentKeys(typed, expected))
                    return false;

                swapCount++;
            }

            return swapCount == 1;
        }

        private bool AreAdjacentKeys(char typed, char expected)
        {
            string adjacentKeys1 = "qwertyuiop";
            string adjacentKeys2 = "asdfghjkl";
            string adjacentKeys3 = "zxcvbnm";

            for (int i = 0; i < adjacentKeys1.Length; i++)
            {
                if (adjacentKeys1[i] == typed)
                {
                    if (i > 0 && adjacentKeys1[i - 1] == expected)
                        return true;
                    if (i < adjacentKeys1.Length - 1 && adjacentKeys1[i + 1] == expected)
                        return true;
                }
            }
            for (int i = 0; i < adjacentKeys2.Length; i++)
            {
                if (adjacentKeys2[i] == typed)
                {
                    if (i > 0 && adjacentKeys2[i - 1] == expected)
                        return true;
                    if (i < adjacentKeys2.Length - 1 && adjacentKeys2[i + 1] == expected)
                        return true;
                }
            }
            for (int i = 0; i < adjacentKeys3.Length; i++)
            {
                if (adjacentKeys3[i] == typed)
                {
                    if (i > 0 && adjacentKeys3[i - 1] == expected)
                        return true;
                    if (i < adjacentKeys3.Length - 1 && adjacentKeys3[i + 1] == expected)
                        return true;
                }
            }
            return false;
        }

        private string NormalizeString(string input)
        {
            return input.ToLowerInvariant().Trim()
                .Replace('č', 'c')
                .Replace('ć', 'c')
                .Replace('đ', 'd')
                .Replace('š', 's')
                .Replace('ž', 'z');
        }
    }
}
