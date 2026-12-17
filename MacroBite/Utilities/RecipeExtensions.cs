using System.Diagnostics.CodeAnalysis;
using MacroBite.Models;

namespace MacroBite.Utilities
{
    /// <summary>
    /// Recipe Model Extensions
    /// </summary>
    public static class RecipeExtensions
    {
        /// <summary>
        /// Check if the recipe is null or new.
        /// </summary>
        public static bool IsNullOrNew([NotNullWhen(false)] this Recipe? recipe)
        {
            return recipe is null || recipe.ID == 0;
        }
    }
}
