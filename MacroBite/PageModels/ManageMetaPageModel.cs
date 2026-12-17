using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MacroBite.Data;
using MacroBite.Models;

namespace MacroBite.PageModels
{
    public partial class ManageMetaPageModel : ObservableObject
    {
        private readonly CategoryRepository _categoryRepository;
        private readonly TagRepository _tagRepository;
        private readonly RecipeRepository _recipeRepository;
        private readonly RecipeItemRepository _recipeItemRepository;
        private readonly DailyLogRepository _dailyLogRepository;

        [ObservableProperty]
        private ObservableCollection<Category> _categories = [];

        [ObservableProperty]
        private ObservableCollection<Tag> _tags = [];

        public ManageMetaPageModel(
            CategoryRepository categoryRepository,
            TagRepository tagRepository,
            RecipeRepository recipeRepository,
            RecipeItemRepository recipeItemRepository,
            DailyLogRepository dailyLogRepository)
        {
            _categoryRepository = categoryRepository;
            _tagRepository = tagRepository;
            _recipeRepository = recipeRepository;
            _recipeItemRepository = recipeItemRepository;
            _dailyLogRepository = dailyLogRepository;
        }

        private async Task LoadData()
        {
            var categoriesList = await _categoryRepository.ListAsync();
            Categories = new ObservableCollection<Category>(categoriesList);
            var tagsList = await _tagRepository.ListAsync();
            Tags = new ObservableCollection<Tag>(tagsList);
        }

        [RelayCommand]
        private Task Appearing()
            => LoadData();

        [RelayCommand]
        private async Task SaveCategories()
        {
            foreach (var category in Categories)
            {
                await _categoryRepository.SaveItemAsync(category);
            }

            await AppShell.DisplayToastAsync("Meal categories saved");
        }

        [RelayCommand]
        private async Task DeleteCategory(Category category)
        {
            Categories.Remove(category);
            await _categoryRepository.DeleteItemAsync(category);
            await AppShell.DisplayToastAsync("Meal category deleted");
        }

        [RelayCommand]
        private async Task AddCategory()
        {
            var category = new Category { Title = "New Meal Type", Color = "#1B7A43" };
            Categories.Add(category);
            await _categoryRepository.SaveItemAsync(category);
            await AppShell.DisplayToastAsync("Meal category added");
        }

        [RelayCommand]
        private async Task SaveTags()
        {
            foreach (var tag in Tags)
            {
                await _tagRepository.SaveItemAsync(tag);
            }

            await AppShell.DisplayToastAsync("Dietary tags saved");
        }

        [RelayCommand]
        private async Task DeleteTag(Tag tag)
        {
            Tags.Remove(tag);
            await _tagRepository.DeleteItemAsync(tag);
            await AppShell.DisplayToastAsync("Dietary tag deleted");
        }

        [RelayCommand]
        private async Task AddTag()
        {
            var tag = new Tag { Title = "New Tag", Color = "#2563EB" };
            Tags.Add(tag);
            await _tagRepository.SaveItemAsync(tag);
            await AppShell.DisplayToastAsync("Dietary tag added");
        }

        [RelayCommand]
        private async Task ClearAllData()
        {
            bool confirmed = await Shell.Current.DisplayAlert(
                "Clear All Data",
                "This will permanently delete all your saved recipes, daily logs, meal categories, and dietary tags. Continue?",
                "Clear All",
                "Cancel");

            if (!confirmed)
                return;

            await _dailyLogRepository.DropTableAsync();
            await _recipeItemRepository.DropTableAsync();
            await _tagRepository.DropTableAsync();
            await _recipeRepository.DropTableAsync();
            await _categoryRepository.DropTableAsync();

            Categories.Clear();
            Tags.Clear();
            await AppShell.DisplayToastAsync("All data cleared");
            await Shell.Current.GoToAsync("//main");
        }
    }
}
