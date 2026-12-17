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
        private readonly UserRepository _userRepository;
        private readonly FollowRepository _followRepository;
        private readonly DailyLogRepository _dailyLogRepository;
        private readonly ShoppingListRepository _shoppingListRepository;
        private readonly AuthService _authService;
        private readonly ModalErrorHandler _errorHandler;

        private List<Recipe> _allRecipes = [];
        private List<ChefSummary> _allChefs = [];

        [ObservableProperty]
        private bool _showingChefsTab;

        [ObservableProperty]
        private List<Recipe> _recipes = [];

        [ObservableProperty]
        private List<ChefSummary> _chefs = [];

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

        public bool ShowingRecipesTab => !ShowingChefsTab;
        public bool HasNoRecipes => Recipes.Count == 0;
        public bool HasNoChefs => Chefs.Count == 0;
        public bool HasTags => AllTags.Count > 0;

        public string ResultsSummary =>
            Recipes.Count == 1 ? "1 recipe" : $"{Recipes.Count} recipes";

        public RecipeListPageModel(
            RecipeRepository recipeRepository,
            CategoryRepository categoryRepository,
            TagRepository tagRepository,
            UserRepository userRepository,
            FollowRepository followRepository,
            DailyLogRepository dailyLogRepository,
            ShoppingListRepository shoppingListRepository,
            AuthService authService,
            ModalErrorHandler errorHandler)
        {
            _recipeRepository = recipeRepository;
            _categoryRepository = categoryRepository;
            _tagRepository = tagRepository;
            _userRepository = userRepository;
            _followRepository = followRepository;
            _dailyLogRepository = dailyLogRepository;
            _shoppingListRepository = shoppingListRepository;
            _authService = authService;
            _errorHandler = errorHandler;
        }

        partial void OnShowingChefsTabChanged(bool value) =>
            OnPropertyChanged(nameof(ShowingRecipesTab));

        partial void OnSearchQueryChanged(string value) => ApplyFilters();
        partial void OnSelectedCategoryChanged(Category? value) => ApplyFilters();
        partial void OnFavoritesOnlyChanged(bool value) => ApplyFilters();

        [RelayCommand]
        private void ShowRecipesTab() => ShowingChefsTab = false;

        [RelayCommand]
        private void ShowChefsTab() => ShowingChefsTab = true;

        [RelayCommand]
        private async Task Appearing()
        {
            try
            {
                int userId = _authService.CurrentUser?.ID ?? 0;
                _allRecipes = await _recipeRepository.ListAsync(userId);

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
                    tag.IsSelected = previouslySelectedTagIds.Contains(tag.ID);

                AllTags = tags;
                OnPropertyChanged(nameof(HasTags));

                var users = await _userRepository.ListAsync();
                var followingIds = await _followRepository.GetFollowingIdsAsync(userId);
                var followerCounts = await _followRepository.GetAllFollowerCountsAsync();

                _allChefs = users
                    .Where(u => u.ID != userId)
                    .Select(u => new ChefSummary
                    {
                        User = u,
                        RecipeCount = _allRecipes.Count(r => r.OwnerUserID == u.ID),
                        FollowerCount = followerCounts.TryGetValue(u.ID, out var fc) ? fc : 0,
                        IsFollowing = followingIds.Contains(u.ID)
                    })
                    .ToList();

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
                query = query.Where(r => r.CategoryID == SelectedCategory.ID);

            if (FavoritesOnly)
                query = query.Where(r => r.IsFavorite);

            var selectedTagIds = AllTags.Where(t => t.IsSelected).Select(t => t.ID).ToList();
            if (selectedTagIds.Count > 0)
                query = query.Where(r => selectedTagIds.All(id => r.Tags.Any(t => t.ID == id)));

            HasActiveFilters =
                !string.IsNullOrWhiteSpace(SearchQuery) ||
                (SelectedCategory is not null && SelectedCategory.ID > 0) ||
                FavoritesOnly ||
                selectedTagIds.Count > 0;

            Recipes = query.ToList();

            IEnumerable<ChefSummary> chefQuery = _allChefs;
            if (!string.IsNullOrWhiteSpace(SearchQuery))
            {
                var term = SearchQuery.Trim();
                chefQuery = chefQuery.Where(c =>
                    c.User.DisplayName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    c.User.Username.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    c.User.Bio.Contains(term, StringComparison.OrdinalIgnoreCase));
            }
            Chefs = chefQuery.ToList();

            OnPropertyChanged(nameof(ResultsSummary));
            OnPropertyChanged(nameof(HasNoRecipes));
            OnPropertyChanged(nameof(HasNoChefs));
        }

        [RelayCommand]
        private async Task ToggleFollowChef(ChefSummary chef)
        {
            int userId = _authService.CurrentUser?.ID ?? 0;
            if (userId <= 0) return;

            if (chef.IsFollowing)
            {
                await _followRepository.UnfollowAsync(userId, chef.User.ID);
                chef.IsFollowing = false;
                chef.FollowerCount = Math.Max(0, chef.FollowerCount - 1);
                await AppShell.DisplayToastAsync($"Unfollowed {chef.User.DisplayName}");
            }
            else
            {
                await _followRepository.FollowAsync(userId, chef.User.ID);
                chef.IsFollowing = true;
                chef.FollowerCount++;
                await AppShell.DisplayToastAsync($"Now following {chef.User.DisplayName}!");
            }
        }

        [RelayCommand]
        private void ToggleTagFilter(Tag tag)
        {
            tag.IsSelected = !tag.IsSelected;
            AllTags = new(AllTags);
            ApplyFilters();
        }

        [RelayCommand]
        private void ToggleFavoritesOnly() => FavoritesOnly = !FavoritesOnly;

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
            int userId = _authService.CurrentUser?.ID ?? 0;
            if (userId <= 0) return;

            bool liked = await _recipeRepository.ToggleFavoriteAsync(userId, recipe.ID);
            recipe.IsFavorite = liked;
            ApplyFilters();
            await AppShell.DisplayToastAsync(liked ? "Liked recipe" : "Removed like");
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
        private Task AddRecipe() =>
            Shell.Current.GoToAsync("recipe");
    }
}
