using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MacroBite.Data;
using MacroBite.Models;
using MacroBite.Services;

namespace MacroBite.PageModels
{
    public partial class MainPageModel : ObservableObject
    {
        private bool _isNavigatedTo;
        private bool _dataLoaded;
        private readonly RecipeRepository _recipeRepository;
        private readonly UserRepository _userRepository;
        private readonly FollowRepository _followRepository;
        private readonly DailyLogRepository _dailyLogRepository;
        private readonly ShoppingListRepository _shoppingListRepository;
        private readonly AuthService _authService;
        private readonly ModalErrorHandler _errorHandler;

        [ObservableProperty]
        private List<Recipe> _feedRecipes = [];

        [ObservableProperty]
        private List<ChefSummary> _suggestedChefs = [];

        [ObservableProperty]
        private List<DailyLogEntry> _todayLogs = [];

        // Daily Macro Goals (per signed-in user)
        [ObservableProperty]
        private int _targetCalories = 2000;

        [ObservableProperty]
        private int _targetProtein = 150;

        [ObservableProperty]
        private int _targetCarbs = 200;

        [ObservableProperty]
        private int _targetFat = 65;

        [ObservableProperty]
        private string _targetCaloriesText = "2000";

        [ObservableProperty]
        private string _targetProteinText = "150";

        [ObservableProperty]
        private string _targetCarbsText = "200";

        [ObservableProperty]
        private string _targetFatText = "65";

        [ObservableProperty]
        private bool _isEditingGoals;

        // Today's Logged Totals
        [ObservableProperty]
        private int _consumedCalories;

        [ObservableProperty]
        private int _consumedProtein;

        [ObservableProperty]
        private int _consumedCarbs;

        [ObservableProperty]
        private int _consumedFat;

        [ObservableProperty]
        private double _caloriesProgress;

        [ObservableProperty]
        private double _proteinProgress;

        [ObservableProperty]
        private double _carbsProgress;

        [ObservableProperty]
        private double _fatProgress;

        [ObservableProperty]
        private string _caloriesRemainingText = string.Empty;

        [ObservableProperty]
        private string _proteinRemainingText = string.Empty;

        [ObservableProperty]
        private string _carbsRemainingText = string.Empty;

        [ObservableProperty]
        private string _fatRemainingText = string.Empty;

        // Quick Stats
        [ObservableProperty]
        private int _myRecipesCount;

        [ObservableProperty]
        private int _followingCount;

        [ObservableProperty]
        private int _shoppingListCount;

        [ObservableProperty]
        private int _loggedMealsToday;

        [ObservableProperty]
        private string _greetingTitle = "Cook Smart, Hit Your Macros";

        [ObservableProperty]
        private bool _isBusy;

        [ObservableProperty]
        private bool _isRefreshing;

        [ObservableProperty]
        private string _today = DateTime.Now.ToString("dddd, MMM d");

        public bool HasFeedRecipes => FeedRecipes.Count > 0;
        public bool HasNoFeedRecipes => FeedRecipes.Count == 0;
        public bool HasSuggestedChefs => SuggestedChefs.Count > 0;
        public bool HasTodayLogs => TodayLogs.Count > 0;

        public string EditGoalsButtonText => IsEditingGoals ? "Cancel" : "Edit Goals";

        public string FeedEmptyMessage => FollowingCount > 0
            ? "The chefs you follow haven't posted any recipes yet. Discover more chefs or create your own recipe!"
            : "Follow chefs to see their new healthy recipes right here in your feed.";

        public MainPageModel(
            RecipeRepository recipeRepository,
            UserRepository userRepository,
            FollowRepository followRepository,
            DailyLogRepository dailyLogRepository,
            ShoppingListRepository shoppingListRepository,
            AuthService authService,
            ModalErrorHandler errorHandler)
        {
            _recipeRepository = recipeRepository;
            _userRepository = userRepository;
            _followRepository = followRepository;
            _dailyLogRepository = dailyLogRepository;
            _shoppingListRepository = shoppingListRepository;
            _authService = authService;
            _errorHandler = errorHandler;

            LoadGoalsFromUser();
        }

        partial void OnIsEditingGoalsChanged(bool value) =>
            OnPropertyChanged(nameof(EditGoalsButtonText));

        private void LoadGoalsFromUser()
        {
            var user = _authService.CurrentUser;
            TargetCalories = user?.TargetCalories ?? 2000;
            TargetProtein = user?.TargetProtein ?? 150;
            TargetCarbs = user?.TargetCarbs ?? 200;
            TargetFat = user?.TargetFat ?? 65;

            TargetCaloriesText = TargetCalories.ToString();
            TargetProteinText = TargetProtein.ToString();
            TargetCarbsText = TargetCarbs.ToString();
            TargetFatText = TargetFat.ToString();

            var firstName = user?.DisplayName?.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
            GreetingTitle = string.IsNullOrWhiteSpace(firstName)
                ? "Cook Smart, Hit Your Macros"
                : $"Welcome back, {firstName}";
        }

        private void RecalculateDailyProgress()
        {
            ConsumedCalories = TodayLogs.Sum(l => l.Calories);
            ConsumedProtein = TodayLogs.Sum(l => l.Protein);
            ConsumedCarbs = TodayLogs.Sum(l => l.Carbs);
            ConsumedFat = TodayLogs.Sum(l => l.Fat);
            LoggedMealsToday = TodayLogs.Count;

            int safeCal = Math.Max(1, TargetCalories);
            int safePro = Math.Max(1, TargetProtein);
            int safeCarb = Math.Max(1, TargetCarbs);
            int safeFat = Math.Max(1, TargetFat);

            CaloriesProgress = Math.Clamp((double)ConsumedCalories / safeCal, 0, 1);
            ProteinProgress = Math.Clamp((double)ConsumedProtein / safePro, 0, 1);
            CarbsProgress = Math.Clamp((double)ConsumedCarbs / safeCarb, 0, 1);
            FatProgress = Math.Clamp((double)ConsumedFat / safeFat, 0, 1);

            CaloriesRemainingText = FormatRemaining(TargetCalories - ConsumedCalories, "kcal");
            ProteinRemainingText = FormatRemaining(TargetProtein - ConsumedProtein, "g");
            CarbsRemainingText = FormatRemaining(TargetCarbs - ConsumedCarbs, "g");
            FatRemainingText = FormatRemaining(TargetFat - ConsumedFat, "g");

            OnPropertyChanged(nameof(HasTodayLogs));
        }

        private static string FormatRemaining(int diff, string unit) =>
            diff >= 0 ? $"{diff} {unit} left" : $"{Math.Abs(diff)} {unit} over";

        private async Task LoadData()
        {
            try
            {
                IsBusy = true;

                Today = DateTime.Now.ToString("dddd, MMM d");
                LoadGoalsFromUser();

                int userId = _authService.CurrentUser?.ID ?? 0;

                var allRecipes = await _recipeRepository.ListAsync(userId);
                var followingIds = await _followRepository.GetFollowingIdsAsync(userId);

                MyRecipesCount = allRecipes.Count(r => r.OwnerUserID == userId);
                FollowingCount = followingIds.Count;

                // Feed shows recipes posted by users you follow!
                FeedRecipes = allRecipes.Where(r => followingIds.Contains(r.OwnerUserID)).ToList();

                // Suggest chefs you don't follow yet
                var allUsers = await _userRepository.ListAsync();
                var followerCounts = await _followRepository.GetAllFollowerCountsAsync();
                SuggestedChefs = allUsers
                    .Where(u => u.ID != userId && !followingIds.Contains(u.ID))
                    .Take(5)
                    .Select(u => new ChefSummary
                    {
                        User = u,
                        RecipeCount = allRecipes.Count(r => r.OwnerUserID == u.ID),
                        FollowerCount = followerCounts.TryGetValue(u.ID, out var fc) ? fc : 0,
                        IsFollowing = false
                    })
                    .ToList();

                var shoppingItems = await _shoppingListRepository.ListByUserAsync(userId);
                ShoppingListCount = shoppingItems.Count(i => !i.IsChecked);

                var todayKey = DateTime.Today.ToString("yyyy-MM-dd");
                TodayLogs = await _dailyLogRepository.ListByDateAsync(userId, todayKey);
                RecalculateDailyProgress();
            }
            finally
            {
                IsBusy = false;
                OnPropertyChanged(nameof(HasFeedRecipes));
                OnPropertyChanged(nameof(HasNoFeedRecipes));
                OnPropertyChanged(nameof(HasSuggestedChefs));
                OnPropertyChanged(nameof(FeedEmptyMessage));
            }
        }

        [RelayCommand]
        private async Task FollowChef(ChefSummary chef)
        {
            int userId = _authService.CurrentUser?.ID ?? 0;
            if (userId <= 0) return;

            if (chef.IsFollowing)
            {
                await _followRepository.UnfollowAsync(userId, chef.User.ID);
                chef.IsFollowing = false;
                chef.FollowerCount = Math.Max(0, chef.FollowerCount - 1);
            }
            else
            {
                await _followRepository.FollowAsync(userId, chef.User.ID);
                chef.IsFollowing = true;
                chef.FollowerCount++;
            }

            await LoadData();
        }

        [RelayCommand]
        private void ToggleEditGoals()
        {
            if (IsEditingGoals)
                LoadGoalsFromUser();

            IsEditingGoals = !IsEditingGoals;
        }

        [RelayCommand]
        private async Task SaveGoals()
        {
            int cals = int.TryParse(TargetCaloriesText, out var c) ? c : 2000;
            int pro = int.TryParse(TargetProteinText, out var p) ? p : 150;
            int carbs = int.TryParse(TargetCarbsText, out var cb) ? cb : 200;
            int fat = int.TryParse(TargetFatText, out var f) ? f : 65;

            await _authService.UpdateDailyGoalsAsync(cals, pro, carbs, fat);
            LoadGoalsFromUser();

            IsEditingGoals = false;
            RecalculateDailyProgress();
            await AppShell.DisplayToastAsync("Daily macro goals updated!");
        }

        [RelayCommand]
        private async Task ToggleFavorite(Recipe recipe)
        {
            int userId = _authService.CurrentUser?.ID ?? 0;
            if (userId <= 0) return;

            bool liked = await _recipeRepository.ToggleFavoriteAsync(userId, recipe.ID);
            recipe.IsFavorite = liked;
            FeedRecipes = new(FeedRecipes);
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

            var shoppingItems = await _shoppingListRepository.ListByUserAsync(userId);
            ShoppingListCount = shoppingItems.Count(i => !i.IsChecked);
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
            TodayLogs = await _dailyLogRepository.ListByDateAsync(userId, entry.DateKey);
            RecalculateDailyProgress();
            await AppShell.DisplayToastAsync($"Logged {recipe.Name} to today's macros!");
        }

        [RelayCommand]
        private async Task DeleteLogEntry(DailyLogEntry entry)
        {
            int userId = _authService.CurrentUser?.ID ?? 0;
            await _dailyLogRepository.DeleteAsync(entry.ID);
            TodayLogs = await _dailyLogRepository.ListByDateAsync(userId, DateTime.Today.ToString("yyyy-MM-dd"));
            RecalculateDailyProgress();
        }

        [RelayCommand]
        private async Task ClearTodayLogs()
        {
            int userId = _authService.CurrentUser?.ID ?? 0;
            await _dailyLogRepository.ClearDateAsync(userId, DateTime.Today.ToString("yyyy-MM-dd"));
            TodayLogs = [];
            RecalculateDailyProgress();
            await AppShell.DisplayToastAsync("Today's macro log cleared");
        }

        [RelayCommand]
        private async Task Refresh()
        {
            try
            {
                IsRefreshing = true;
                await LoadData();
            }
            catch (Exception e)
            {
                _errorHandler.HandleError(e);
            }
            finally
            {
                IsRefreshing = false;
            }
        }

        [RelayCommand]
        private void NavigatedTo() => _isNavigatedTo = true;

        [RelayCommand]
        private void NavigatedFrom() => _isNavigatedTo = false;

        [RelayCommand]
        private async Task Appearing()
        {
            if (!_dataLoaded)
            {
                _dataLoaded = true;
                await Refresh();
            }
            else if (!_isNavigatedTo)
            {
                await Refresh();
            }
        }

        [RelayCommand]
        private Task AddRecipe() => Shell.Current.GoToAsync("recipe");

        [RelayCommand]
        private Task GoToMyRecipes() => Shell.Current.GoToAsync("//myrecipes");

        [RelayCommand]
        private Task GoToDiscover() => Shell.Current.GoToAsync("//discover");

        [RelayCommand]
        private Task GoToShoppingList() => Shell.Current.GoToAsync("//shopping");

        [RelayCommand]
        private Task NavigateToRecipe(Recipe recipe) =>
            Shell.Current.GoToAsync($"recipe?id={recipe.ID}");
    }
}
