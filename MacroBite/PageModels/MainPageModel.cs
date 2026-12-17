using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MacroBite.Models;

namespace MacroBite.PageModels
{
    public partial class MainPageModel : ObservableObject, IRecipeItemPageModel
    {
        private bool _isNavigatedTo;
        private bool _dataLoaded;
        private readonly RecipeRepository _recipeRepository;
        private readonly RecipeItemRepository _recipeItemRepository;
        private readonly DailyLogRepository _dailyLogRepository;
        private readonly ModalErrorHandler _errorHandler;

        [ObservableProperty]
        private List<RecipeItem> _mealPrepItems = [];

        [ObservableProperty]
        private List<Recipe> _recipes = [];

        [ObservableProperty]
        private List<DailyLogEntry> _todayLogs = [];

        // Daily Macro Goals (user-customizable)
        [ObservableProperty]
        private int _targetCalories;

        [ObservableProperty]
        private int _targetProtein;

        [ObservableProperty]
        private int _targetCarbs;

        [ObservableProperty]
        private int _targetFat;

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

        // Overview stats
        [ObservableProperty]
        private int _totalRecipes;

        [ObservableProperty]
        private int _favoriteCount;

        [ObservableProperty]
        private int _loggedMealsToday;

        [ObservableProperty]
        private int _averageProtein;

        [ObservableProperty]
        private bool _isBusy;

        [ObservableProperty]
        private bool _isRefreshing;

        [ObservableProperty]
        private string _today = DateTime.Now.ToString("dddd, MMM d");

        public bool HasRecipes => Recipes.Count > 0;
        public bool HasNoRecipes => Recipes.Count == 0;
        public bool HasPrepItems => MealPrepItems.Count > 0;
        public bool HasTodayLogs => TodayLogs.Count > 0;

        public bool HasCompletedItems
            => MealPrepItems?.Any(i => i.IsCompleted) ?? false;

        public string EditGoalsButtonText => IsEditingGoals ? "Cancel" : "Edit Goals";

        public MainPageModel(
            RecipeRepository recipeRepository,
            RecipeItemRepository recipeItemRepository,
            DailyLogRepository dailyLogRepository,
            ModalErrorHandler errorHandler)
        {
            _recipeRepository = recipeRepository;
            _recipeItemRepository = recipeItemRepository;
            _dailyLogRepository = dailyLogRepository;
            _errorHandler = errorHandler;

            LoadGoalsFromPreferences();
        }

        partial void OnIsEditingGoalsChanged(bool value) =>
            OnPropertyChanged(nameof(EditGoalsButtonText));

        private void LoadGoalsFromPreferences()
        {
            TargetCalories = Preferences.Default.Get(Constants.TargetCaloriesKey, 2000);
            TargetProtein = Preferences.Default.Get(Constants.TargetProteinKey, 150);
            TargetCarbs = Preferences.Default.Get(Constants.TargetCarbsKey, 200);
            TargetFat = Preferences.Default.Get(Constants.TargetFatKey, 65);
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
                LoadGoalsFromPreferences();

                var recipes = await _recipeRepository.ListAsync();
                Recipes = recipes;

                TotalRecipes = recipes.Count;
                FavoriteCount = recipes.Count(r => r.IsFavorite);
                AverageProtein = recipes.Count > 0 ? (int)Math.Round(recipes.Average(r => r.Protein)) : 0;

                var todayKey = DateTime.Today.ToString("yyyy-MM-dd");
                TodayLogs = await _dailyLogRepository.ListByDateAsync(todayKey);
                RecalculateDailyProgress();

                var allItems = await _recipeItemRepository.ListAsync();
                MealPrepItems = allItems.Where(i => !i.IsStep).Take(12).ToList();
            }
            finally
            {
                IsBusy = false;
                OnPropertyChanged(nameof(HasRecipes));
                OnPropertyChanged(nameof(HasNoRecipes));
                OnPropertyChanged(nameof(HasPrepItems));
                OnPropertyChanged(nameof(HasCompletedItems));
            }
        }

        [RelayCommand]
        private void ToggleEditGoals()
        {
            if (IsEditingGoals)
                LoadGoalsFromPreferences();

            IsEditingGoals = !IsEditingGoals;
        }

        [RelayCommand]
        private async Task SaveGoals()
        {
            TargetCalories = Math.Max(500, TargetCalories);
            TargetProtein = Math.Max(10, TargetProtein);
            TargetCarbs = Math.Max(0, TargetCarbs);
            TargetFat = Math.Max(10, TargetFat);

            Preferences.Default.Set(Constants.TargetCaloriesKey, TargetCalories);
            Preferences.Default.Set(Constants.TargetProteinKey, TargetProtein);
            Preferences.Default.Set(Constants.TargetCarbsKey, TargetCarbs);
            Preferences.Default.Set(Constants.TargetFatKey, TargetFat);

            IsEditingGoals = false;
            RecalculateDailyProgress();
            await AppShell.DisplayToastAsync("Daily macro goals updated!");
        }

        [RelayCommand]
        private async Task LogRecipeToday(Recipe recipe)
        {
            var entry = new DailyLogEntry
            {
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
            TodayLogs = await _dailyLogRepository.ListByDateAsync(entry.DateKey);
            RecalculateDailyProgress();
            await AppShell.DisplayToastAsync($"Logged {recipe.Name} to today's macros!");
        }

        [RelayCommand]
        private async Task DeleteLogEntry(DailyLogEntry entry)
        {
            await _dailyLogRepository.DeleteAsync(entry.ID);
            TodayLogs = await _dailyLogRepository.ListByDateAsync(DateTime.Today.ToString("yyyy-MM-dd"));
            RecalculateDailyProgress();
        }

        [RelayCommand]
        private async Task ClearTodayLogs()
        {
            await _dailyLogRepository.ClearDateAsync(DateTime.Today.ToString("yyyy-MM-dd"));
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
        private void NavigatedTo() =>
            _isNavigatedTo = true;

        [RelayCommand]
        private void NavigatedFrom() =>
            _isNavigatedTo = false;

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
        private Task ItemCompleted(RecipeItem item)
        {
            OnPropertyChanged(nameof(HasCompletedItems));
            return _recipeItemRepository.SaveItemAsync(item);
        }

        [RelayCommand]
        private Task AddRecipe()
            => Shell.Current.GoToAsync("recipe");

        [RelayCommand]
        private Task BrowseAllRecipes()
            => Shell.Current.GoToAsync("//recipes");

        [RelayCommand]
        private Task NavigateToRecipe(Recipe recipe)
            => Shell.Current.GoToAsync($"recipe?id={recipe.ID}");

        [RelayCommand]
        private Task NavigateToItem(RecipeItem item)
            => Shell.Current.GoToAsync($"recipeitem?id={item.ID}");

        [RelayCommand]
        private async Task CleanCompletedItems()
        {
            var completedItems = MealPrepItems.Where(i => i.IsCompleted).ToList();
            foreach (var item in completedItems)
            {
                item.IsCompleted = false;
                await _recipeItemRepository.SaveItemAsync(item);
            }

            OnPropertyChanged(nameof(HasCompletedItems));
            MealPrepItems = new(MealPrepItems);
            await AppShell.DisplayToastAsync("Prep checklist reset!");
        }
    }
}
