using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MacroBite.Data;
using MacroBite.Models;
using MacroBite.Pages.Modals;
using MacroBite.Services;

namespace MacroBite.PageModels
{
    public partial class ManageMetaPageModel : ObservableObject
    {
        private readonly CategoryRepository _categoryRepository;
        private readonly TagRepository _tagRepository;
        private readonly RecipeRepository _recipeRepository;
        private readonly RecipeItemRepository _recipeItemRepository;
        private readonly DailyLogRepository _dailyLogRepository;
        private readonly RatingRepository _ratingRepository;
        private readonly ShoppingListRepository _shoppingListRepository;
        private readonly AuthService _authService;

        [ObservableProperty]
        private ObservableCollection<Category> _categories = [];

        [ObservableProperty]
        private ObservableCollection<Tag> _tags = [];

        [ObservableProperty]
        private bool _isAdmin;

        public bool IsReadOnly => !IsAdmin;

        public ManageMetaPageModel(
            CategoryRepository categoryRepository,
            TagRepository tagRepository,
            RecipeRepository recipeRepository,
            RecipeItemRepository recipeItemRepository,
            DailyLogRepository dailyLogRepository,
            RatingRepository ratingRepository,
            ShoppingListRepository shoppingListRepository,
            AuthService authService)
        {
            _categoryRepository = categoryRepository;
            _tagRepository = tagRepository;
            _recipeRepository = recipeRepository;
            _recipeItemRepository = recipeItemRepository;
            _dailyLogRepository = dailyLogRepository;
            _ratingRepository = ratingRepository;
            _shoppingListRepository = shoppingListRepository;
            _authService = authService;
        }

        partial void OnIsAdminChanged(bool value) =>
            OnPropertyChanged(nameof(IsReadOnly));

        private async Task LoadData()
        {
            IsAdmin = _authService.IsAdmin;
            var categoriesList = await _categoryRepository.ListAsync();
            Categories = new ObservableCollection<Category>(categoriesList);
            var tagsList = await _tagRepository.ListAsync();
            Tags = new ObservableCollection<Tag>(tagsList);
        }

        [RelayCommand]
        private Task Appearing()
            => LoadData();

        [RelayCommand]
        private async Task PickCategoryColor(Category category)
        {
            if (!IsAdmin)
            {
                await Shell.Current.DisplayAlert("Admin Required", "Only Admin accounts can modify global meal categories.", "OK");
                return;
            }

            var chosenHex = await ColorPickerModalPage.ShowAsync(category.Color, category.Title);
            if (!string.IsNullOrWhiteSpace(chosenHex))
            {
                category.Color = chosenHex;
                await _categoryRepository.SaveItemAsync(category);
                await LoadData();
                await AppShell.DisplayToastAsync($"Updated color for {category.Title}");
            }
        }

        [RelayCommand]
        private async Task PickTagColor(Tag tag)
        {
            if (!IsAdmin)
            {
                await Shell.Current.DisplayAlert("Admin Required", "Only Admin accounts can modify global dietary tags.", "OK");
                return;
            }

            var chosenHex = await ColorPickerModalPage.ShowAsync(tag.Color, tag.Title);
            if (!string.IsNullOrWhiteSpace(chosenHex))
            {
                tag.Color = chosenHex;
                await _tagRepository.SaveItemAsync(tag);
                await LoadData();
                await AppShell.DisplayToastAsync($"Updated color for {tag.Title}");
            }
        }

        [RelayCommand]
        private async Task SaveCategories()
        {
            if (!IsAdmin) return;

            foreach (var category in Categories)
            {
                await _categoryRepository.SaveItemAsync(category);
            }

            await AppShell.DisplayToastAsync("Meal categories saved");
        }

        [RelayCommand]
        private async Task DeleteCategory(Category category)
        {
            if (!IsAdmin) return;

            Categories.Remove(category);
            await _categoryRepository.DeleteItemAsync(category);
            await AppShell.DisplayToastAsync("Meal category deleted");
        }

        [RelayCommand]
        private async Task AddCategory()
        {
            if (!IsAdmin) return;

            var category = new Category { Title = "New Meal Type", Color = "#1B7A43" };
            Categories.Add(category);
            await _categoryRepository.SaveItemAsync(category);
            await AppShell.DisplayToastAsync("Meal category added");
        }

        [RelayCommand]
        private async Task SaveTags()
        {
            if (!IsAdmin) return;

            foreach (var tag in Tags)
            {
                await _tagRepository.SaveItemAsync(tag);
            }

            await AppShell.DisplayToastAsync("Dietary tags saved");
        }

        [RelayCommand]
        private async Task DeleteTag(Tag tag)
        {
            if (!IsAdmin) return;

            Tags.Remove(tag);
            await _tagRepository.DeleteItemAsync(tag);
            await AppShell.DisplayToastAsync("Dietary tag deleted");
        }

        [RelayCommand]
        private async Task AddTag()
        {
            if (!IsAdmin) return;

            var tag = new Tag { Title = "New Tag", Color = "#2563EB" };
            Tags.Add(tag);
            await _tagRepository.SaveItemAsync(tag);
            await AppShell.DisplayToastAsync("Dietary tag added");
        }

        [RelayCommand]
        private async Task ClearAllData()
        {
            if (!IsAdmin)
            {
                await Shell.Current.DisplayAlert("Admin Required", "Only Admin accounts can clear all application data.", "OK");
                return;
            }

            bool confirmed = await Shell.Current.DisplayAlert(
                "Clear All Data",
                "This will permanently delete all saved recipes, daily logs, meal categories, and dietary tags (user accounts will be preserved). Continue?",
                "Clear All",
                "Cancel");

            if (!confirmed)
                return;

            await _dailyLogRepository.DropTableAsync();
            await _shoppingListRepository.DropTableAsync();
            await _ratingRepository.DropTableAsync();
            await _recipeItemRepository.DropTableAsync();
            await _tagRepository.DropTableAsync();
            await _recipeRepository.DropTableAsync();
            await _categoryRepository.DropTableAsync();

            Categories.Clear();
            Tags.Clear();
            await AppShell.DisplayToastAsync("All recipe data cleared");
            await Shell.Current.GoToAsync("//main");
        }
    }
}
