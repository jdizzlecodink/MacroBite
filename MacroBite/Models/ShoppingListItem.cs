using CommunityToolkit.Mvvm.ComponentModel;

namespace MacroBite.Models
{
    public partial class ShoppingListItem : ObservableObject
    {
        public int ID { get; set; }
        public int UserID { get; set; }
        public int RecipeID { get; set; }
        public string RecipeName { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;

        [ObservableProperty]
        private bool _isChecked;

        public bool HasRecipeSource => !string.IsNullOrWhiteSpace(RecipeName);
        public string SourceDisplay => HasRecipeSource ? $"From: {RecipeName}" : "Custom item";
    }
}
