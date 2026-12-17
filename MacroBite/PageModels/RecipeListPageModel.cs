using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MacroBite.Data;
using MacroBite.Models;
using MacroBite.Services;

namespace MacroBite.PageModels
{
    public partial class RecipeListPageModel : ObservableObject
    {
        private readonly RecipeRepository _recipeRepository;
        private readonly CategoryRepository _categoryRepository;
        private readonly TagRepository _tagRepository;
        private readonly DailyLogRepository _dailyLogRepository;
        private readonly AuthService _authService;
        private readonly ModalErrorHandler _errorHandler;

        private List<Recipe> _allRecipes = [];

        [ObservableProperty]
        private List<Recipe> _recipes = [];

        [ObservableProperty]
        private List<Category> _categories = [];

        [ObservableProperty]
        private Category? _selectedCategory;

        [ObservableProperty]
        private List<Tag> _allTags = [];

        [ObservableProperty]
        private string _searchQuery = string.Empty;

        [ObservableProperty]
        private bool _favoritesOnly;

        [ObservableProperty]
        private bool _hasActiveFilters;

        public bool HasNoRecipes => Recipes.Count == 0;
        public bool HasTags => AllTags.Count > 0;

        public string ResultsSummary =>
            Recipes.Count == 1 ? "1 recipe" : $"{Recipes.Count} recipes";

        public RecipeListPageModel(
            RecipeRepository recipeRepository,
            CategoryRepository categoryRepository,
            TagRepository tagRepository,
            DailyLogRepository dailyLogRepository,
            AuthService authService,
            ModalErrorHandler errorHandler)
        {
            _recipeRepository = recipeRepository;
            _categoryRepository = categoryRepository;
            _tagRepository = tagRepository;
            _dailyLogRepository = dailyLogRepository;
            _authService = authService;
            _errorHandler = errorHandler;
        }

        partial void OnSearchQueryChanged(string value) => ApplyFilters();
        partial void OnSelectedCategoryChanged(Category? value) => ApplyFilters();
        partial void OnFavoritesOnlyChanged(bool value) => ApplyFilters();

        [RelayCommand]
        private async Task Appearing()
        {
            try
            {
                _allRecipes = await _recipeRepository.ListAsync();

                var dbCategories = await _categoryRepository.ListAsync();
                var categoryList = new List<Category>
                {
                    new() { ID = 0, Title = "All Meals", Color = "#1B7A43" }
                };
                categoryList.AddRange(dbCategories);
                Categories = categoryList;

                if (SelectedCategory is null || !categoryList.Any(c => c.ID == SelectedCategory.ID))
                    SelectedCategory = categoryList[0];

                var previouslySelectedTagIds = AllTags.Where(t => t.IsSelected).Select(t => t.ID).ToHashSet();
                var tags = await _tagRepository.ListAsync();
                foreach (var tag in tags)
                {
                    tag.IsSelected = previouslySelectedTagIds.Contains(tag.ID);
                }
                AllTags = tags;
                OnPropertyChanged(nameof(HasTags));

                ApplyFilters();
            }
            catch (Exception ex)
            {
                _errorHandler.HandleError(ex);
            }
        }

        private void ApplyFilters()
        {
            IEnumerable<Recipe> query = _allRecipes;

            if (!string.IsNullOrWhiteSpace(SearchQuery))
            {
                var term = SearchQuery.Trim();
                query = query.Where(r =>
                    r.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    r.Description.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    r.Author.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    r.Tags.Any(t => t.Title.Contains(term, StringComparison.OrdinalIgnoreCase)));
            }

            if (SelectedCategory is not null && SelectedCategory.ID > 0)
            {
                query = query.Where(r => r.CategoryID == SelectedCategory.ID);
            }

            if (FavoritesOnly)
            {
                query = query.Where(r => r.IsFavorite);
            }

            var selectedTagIds = AllTags.Where(t => t.IsSelected).Select(t => t.ID).ToList();
            if (selectedTagIds.Count > 0)
            {
                query = query.Where(r => selectedTagIds.All(id => r.Tags.Any(t => t.ID == id)));
            }

            HasActiveFilters =
                !string.IsNullOrWhiteSpace(SearchQuery) ||
                (SelectedCategory is not null && SelectedCategory.ID > 0) ||
                FavoritesOnly ||
                selectedTagIds.Count > 0;

            Recipes = query.ToList();
            OnPropertyChanged(nameof(ResultsSummary));
            OnPropertyChanged(nameof(HasNoRecipes));
        }

        [RelayCommand]
        private void ToggleTagFilter(Tag tag)
        {
            tag.IsSelected = !tag.IsSelected;
            AllTags = new(AllTags);
            ApplyFilters();
        }

        [RelayCommand]
        private void ToggleFavoritesOnly()
        {
            FavoritesOnly = !FavoritesOnly;
        }

        [RelayCommand]
        private void ClearFilters()
        {
            SearchQuery = string.Empty;
            FavoritesOnly = false;
            if (Categories.Count > 0)
                SelectedCategory = Categories[0];

            foreach (var tag in AllTags)
                tag.IsSelected = false;

            AllTags = new(AllTags);
            ApplyFilters();
        }

        [RelayCommand]
        private async Task ToggleFavorite(Recipe recipe)
        {
            recipe.IsFavorite = !recipe.IsFavorite;
            await _recipeRepository.ToggleFavoriteAsync(recipe.ID, recipe.IsFavorite);
            ApplyFilters();
            await AppShell.DisplayToastAsync(recipe.IsFavorite ? "Added to favorites" : "Removed from favorites");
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
        private Task NavigateToRecipe(Recipe recipe)
            => Shell.Current.GoToAsync($"recipe?id={recipe.ID}");

        [RelayCommand]
        private Task AddRecipe()
            => Shell.Current.GoToAsync("recipe");
    }
}
