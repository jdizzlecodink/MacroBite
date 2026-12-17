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
        private readonly CategoryRepository _categoryRepository;
        private readonly ModalErrorHandler _errorHandler;
        private readonly SeedDataService _seedDataService;

        [ObservableProperty]
        private List<CategoryChartData> _categoryData = [];

        [ObservableProperty]
        private List<Brush> _categoryColors = [];

        [ObservableProperty]
        private List<RecipeItem> _mealPrepItems = [];

        [ObservableProperty]
        private List<Recipe> _recipes = [];

        [ObservableProperty]
        private int _totalRecipes;

        [ObservableProperty]
        private int _favoriteCount;

        [ObservableProperty]
        private int _averageCalories;

        [ObservableProperty]
        private int _averageProtein;

        [ObservableProperty]
        private bool _isBusy;

        [ObservableProperty]
        private bool _isRefreshing;

        [ObservableProperty]
        private string _today = DateTime.Now.ToString("dddd, MMM d");

        public bool HasCompletedItems
            => MealPrepItems?.Any(i => i.IsCompleted) ?? false;

        public MainPageModel(
            SeedDataService seedDataService,
            RecipeRepository recipeRepository,
            RecipeItemRepository recipeItemRepository,
            CategoryRepository categoryRepository,
            ModalErrorHandler errorHandler)
        {
            _recipeRepository = recipeRepository;
            _recipeItemRepository = recipeItemRepository;
            _categoryRepository = categoryRepository;
            _errorHandler = errorHandler;
            _seedDataService = seedDataService;
        }

        private async Task LoadData()
        {
            try
            {
                IsBusy = true;

                var recipes = await _recipeRepository.ListAsync();
                Recipes = recipes;

                TotalRecipes = recipes.Count;
                FavoriteCount = recipes.Count(r => r.IsFavorite);
                AverageCalories = recipes.Count > 0 ? (int)Math.Round(recipes.Average(r => r.Calories)) : 0;
                AverageProtein = recipes.Count > 0 ? (int)Math.Round(recipes.Average(r => r.Protein)) : 0;

                var chartData = new List<CategoryChartData>();
                var chartColors = new List<Brush>();

                var categories = await _categoryRepository.ListAsync();
                foreach (var category in categories)
                {
                    int recipeCount = recipes.Count(r => r.CategoryID == category.ID);
                    if (recipeCount > 0)
                    {
                        chartColors.Add(category.ColorBrush);
                        chartData.Add(new(category.Title, recipeCount));
                    }
                }

                CategoryData = chartData;
                CategoryColors = chartColors;

                var allItems = await _recipeItemRepository.ListAsync();
                MealPrepItems = allItems.Where(i => !i.IsStep).Take(12).ToList();
            }
            finally
            {
                IsBusy = false;
                OnPropertyChanged(nameof(HasCompletedItems));
            }
        }

        private async Task InitData(SeedDataService seedDataService)
        {
            bool isSeeded = Preferences.Default.ContainsKey(Constants.SeededPreferenceKey);

            if (!isSeeded)
            {
                await seedDataService.LoadSeedDataAsync();
            }

            Preferences.Default.Set(Constants.SeededPreferenceKey, true);
            await Refresh();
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
                await InitData(_seedDataService);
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
