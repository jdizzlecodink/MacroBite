using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MacroBite.Data;
using MacroBite.Models;
using MacroBite.Services;

namespace MacroBite.PageModels
{
    public partial class MyRecipesPageModel : ObservableObject
    {
        private readonly RecipeRepository _recipeRepository;
        private readonly DailyLogRepository _dailyLogRepository;
        private readonly ShoppingListRepository _shoppingListRepository;
        private readonly AuthService _authService;
        private readonly ModalErrorHandler _errorHandler;

        private List<Recipe> _allRecipes = [];

        [ObservableProperty]
        private List<Recipe> _displayedRecipes = [];

        [ObservableProperty]
        private bool _showingLiked;

        [ObservableProperty]
        private int _myRecipeCount;

        [ObservableProperty]
        private int _likedRecipeCount;

        public bool ShowingCreated => !ShowingLiked;
        public bool HasNoRecipes => DisplayedRecipes.Count == 0;

        public string EmptyTitle => ShowingLiked
            ? "No liked recipes yet"
            : "You haven't created any recipes yet";

        public string EmptySubtitle => ShowingLiked
            ? "Tap the heart on any recipe in Discover or your Feed to save it here."
            : "Every recipe you create appears here in My Recipes and is shared with your followers.";

        public MyRecipesPageModel(
            RecipeRepository recipeRepository,
            DailyLogRepository dailyLogRepository,
            ShoppingListRepository shoppingListRepository,
            AuthService authService,
            ModalErrorHandler errorHandler)
        {
            _recipeRepository = recipeRepository;
            _dailyLogRepository = dailyLogRepository;
            _shoppingListRepository = shoppingListRepository;
            _authService = authService;
            _errorHandler = errorHandler;
        }

        partial void OnShowingLikedChanged(bool value)
        {
            OnPropertyChanged(nameof(ShowingCreated));
            OnPropertyChanged(nameof(EmptyTitle));
            OnPropertyChanged(nameof(EmptySubtitle));
            ApplyTabFilter();
        }

        [RelayCommand]
        private async Task Appearing()
        {
            try
            {
                int userId = _authService.CurrentUser?.ID ?? 0;
                _allRecipes = await _recipeRepository.ListAsync(userId);
                MyRecipeCount = _allRecipes.Count(r => r.OwnerUserID == userId);
                LikedRecipeCount = _allRecipes.Count(r => r.IsFavorite);
                ApplyTabFilter();
            }
            catch (Exception ex)
            {
                _errorHandler.HandleError(ex);
            }
        }

        private void ApplyTabFilter()
        {
            int userId = _authService.CurrentUser?.ID ?? 0;
            DisplayedRecipes = ShowingLiked
                ? _allRecipes.Where(r => r.IsFavorite).ToList()
                : _allRecipes.Where(r => r.OwnerUserID == userId).ToList();

            OnPropertyChanged(nameof(HasNoRecipes));
        }

        [RelayCommand]
        private void ShowCreatedTab() => ShowingLiked = false;

        [RelayCommand]
        private void ShowLikedTab() => ShowingLiked = true;

        [RelayCommand]
        private async Task ToggleFavorite(Recipe recipe)
        {
            int userId = _authService.CurrentUser?.ID ?? 0;
            if (userId <= 0) return;

            bool liked = await _recipeRepository.ToggleFavoriteAsync(userId, recipe.ID);
            recipe.IsFavorite = liked;
            LikedRecipeCount = _allRecipes.Count(r => r.IsFavorite);
            ApplyTabFilter();
            await AppShell.DisplayToastAsync(liked ? "Liked recipe" : "Removed from liked");
        }

        [RelayCommand]
        private async Task AddToShoppingList(Recipe recipe)
        {
            int userId = _authService.CurrentUser?.ID ?? 0;
            if (userId <= 0) return;

            int count = await _shoppingListRepository.AddRecipeIngredientsAsync(userId, recipe);
            if (count == 0)
            {
                await Shell.Current.DisplayAlert("No Ingredients", $"\"{recipe.Name}\" doesn't have any ingredients listed yet.", "OK");
                return;
            }

            await Shell.Current.DisplayAlert("Added to Shopping List", $"Added {count} {(count == 1 ? "ingredient" : "ingredients")} from \"{recipe.Name}\" to your Shopping List.", "OK");
        }

        [RelayCommand]
        private async Task LogRecipeToday(Recipe recipe)
        {
            int userId = _authService.CurrentUser?.ID ?? 0;
            var entry = new DailyLogEntry
            {
                UserID = userId,
                DateKey = DateTime.Today.ToString("yyyy-MM-dd"),
                RecipeID = recipe.ID,
                RecipeName = recipe.Name,
                Calories = recipe.Calories,
                Protein = recipe.Protein,
                Carbs = recipe.Carbs,
                Fat = recipe.Fat,
                LoggedTime = DateTime.Now.ToString("h:mm tt")
            };

            await _dailyLogRepository.AddAsync(entry);
            await AppShell.DisplayToastAsync($"Logged {recipe.Name} to today's macros!");
        }

        [RelayCommand]
        private Task NavigateToRecipe(Recipe recipe) =>
            Shell.Current.GoToAsync($"recipe?id={recipe.ID}");

        [RelayCommand]
        private Task CreateRecipe() =>
            Shell.Current.GoToAsync("recipe");
    }
}
