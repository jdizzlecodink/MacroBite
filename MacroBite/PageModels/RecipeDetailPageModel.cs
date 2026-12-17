using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MacroBite.Models;

namespace MacroBite.PageModels
{
    public partial class RecipeDetailPageModel : ObservableObject, IQueryAttributable, IRecipeItemPageModel
    {
        private Recipe? _recipe;
        private readonly RecipeRepository _recipeRepository;
        private readonly RecipeItemRepository _recipeItemRepository;
        private readonly CategoryRepository _categoryRepository;
        private readonly TagRepository _tagRepository;
        private readonly DailyLogRepository _dailyLogRepository;
        private readonly ModalErrorHandler _errorHandler;

        [ObservableProperty]
        private string _name = string.Empty;

        [ObservableProperty]
        private string _description = string.Empty;

        [ObservableProperty]
        private string _author = "MacroBite Kitchen";

        [ObservableProperty]
        private int _prepTimeMinutes = 10;

        [ObservableProperty]
        private int _cookTimeMinutes = 15;

        [ObservableProperty]
        private int _servings = 2;

        [ObservableProperty]
        private int _calories;

        [ObservableProperty]
        private int _protein;

        [ObservableProperty]
        private int _carbs;

        [ObservableProperty]
        private int _fat;

        [ObservableProperty]
        private bool _isFavorite;

        [ObservableProperty]
        private List<RecipeItem> _ingredients = [];

        [ObservableProperty]
        private List<RecipeItem> _steps = [];

        [ObservableProperty]
        private List<Category> _categories = [];

        [ObservableProperty]
        private Category? _category;

        [ObservableProperty]
        private int _categoryIndex = -1;

        [ObservableProperty]
        private List<Tag> _allTags = [];

        [ObservableProperty]
        private List<MacroChartData> _macroChartData = [];

        [ObservableProperty]
        private List<Brush> _macroChartColors =
        [
            new SolidColorBrush(Color.FromArgb("#2563EB")),
            new SolidColorBrush(Color.FromArgb("#D97706")),
            new SolidColorBrush(Color.FromArgb("#DB2777"))
        ];

        [ObservableProperty]
        private string _macroSplitSummary = "Enter macros to see calorie breakdown";

        [ObservableProperty]
        private IconData _icon;

        [ObservableProperty]
        private bool _isBusy;

        [ObservableProperty]
        private List<IconData> _icons =
        [
            new IconData { Icon = FluentUI.bowl_salad_24_regular, Description = "Salad Bowl" },
            new IconData { Icon = FluentUI.food_chicken_leg_24_regular, Description = "Chicken & Poultry" },
            new IconData { Icon = FluentUI.food_fish_24_regular, Description = "Seafood & Fish" },
            new IconData { Icon = FluentUI.food_egg_24_regular, Description = "Breakfast & Eggs" },
            new IconData { Icon = FluentUI.food_apple_24_regular, Description = "Fruit & Sweets" },
            new IconData { Icon = FluentUI.food_carrot_24_regular, Description = "Veggie Dish" },
            new IconData { Icon = FluentUI.food_grains_24_regular, Description = "Grains & Oats" },
            new IconData { Icon = FluentUI.drink_to_go_24_regular, Description = "Smoothie & Shake" },
            new IconData { Icon = FluentUI.food_24_regular, Description = "Meal" }
        ];

        public bool HasCompletedItems
            => _recipe?.Items.Any(i => i.IsCompleted) ?? false;

        public string FavoriteLabel => IsFavorite ? "Saved" : "Favorite";

        public RecipeDetailPageModel(
            RecipeRepository recipeRepository,
            RecipeItemRepository recipeItemRepository,
            CategoryRepository categoryRepository,
            TagRepository tagRepository,
            DailyLogRepository dailyLogRepository,
            ModalErrorHandler errorHandler)
        {
            _recipeRepository = recipeRepository;
            _recipeItemRepository = recipeItemRepository;
            _categoryRepository = categoryRepository;
            _tagRepository = tagRepository;
            _dailyLogRepository = dailyLogRepository;
            _errorHandler = errorHandler;
            _icon = _icons.First();
            UpdateMacroChart();
        }

        partial void OnProteinChanged(int value) => UpdateMacroChart();
        partial void OnCarbsChanged(int value) => UpdateMacroChart();
        partial void OnFatChanged(int value) => UpdateMacroChart();
        partial void OnIsFavoriteChanged(bool value) => OnPropertyChanged(nameof(FavoriteLabel));

        private void UpdateMacroChart()
        {
            int proteinCals = Math.Max(0, Protein) * 4;
            int carbsCals = Math.Max(0, Carbs) * 4;
            int fatCals = Math.Max(0, Fat) * 9;
            int totalMacroCals = proteinCals + carbsCals + fatCals;

            if (totalMacroCals <= 0)
            {
                MacroChartData =
                [
                    new("Protein", 0, 1),
                    new("Carbs", 0, 1),
                    new("Fat", 0, 1)
                ];
                MacroSplitSummary = "Enter protein, carbs, and fat grams to visualize macro split";
                return;
            }

            int pPct = (int)Math.Round(proteinCals * 100.0 / totalMacroCals);
            int cPct = (int)Math.Round(carbsCals * 100.0 / totalMacroCals);
            int fPct = Math.Max(0, 100 - pPct - cPct);

            MacroChartData =
            [
                new($"Protein ({Protein}g)", Protein, proteinCals),
                new($"Carbs ({Carbs}g)", Carbs, carbsCals),
                new($"Fat ({Fat}g)", Fat, fatCals)
            ];

            MacroSplitSummary = $"Macro Split: {pPct}% Protein · {cPct}% Carbs · {fPct}% Fat";
        }

        private void SplitItems(List<RecipeItem> items)
        {
            Ingredients = items.Where(i => !i.IsStep).ToList();
            Steps = items.Where(i => i.IsStep).ToList();
            OnPropertyChanged(nameof(HasCompletedItems));
        }

        public void ApplyQueryAttributes(IDictionary<string, object> query)
        {
            if (query.ContainsKey("id"))
            {
                int id = Convert.ToInt32(query["id"]);
                LoadData(id).FireAndForgetSafeAsync(_errorHandler);
            }
            else if (query.ContainsKey("refresh"))
            {
                RefreshData().FireAndForgetSafeAsync(_errorHandler);
            }
            else
            {
                Task.WhenAll(LoadCategories(), LoadTags()).FireAndForgetSafeAsync(_errorHandler);
                _recipe = new()
                {
                    Author = "MacroBite Kitchen",
                    PrepTimeMinutes = 10,
                    CookTimeMinutes = 15,
                    Servings = 2,
                    Tags = [],
                    Items = []
                };
                SplitItems(_recipe.Items);
            }
        }

        private async Task LoadCategories()
        {
            Categories = await _categoryRepository.ListAsync();
            if (Category is null && Categories.Count > 0)
            {
                Category = Categories[0];
                CategoryIndex = 0;
            }
        }

        private async Task LoadTags() =>
            AllTags = await _tagRepository.ListAsync();

        private async Task RefreshData()
        {
            if (_recipe.IsNullOrNew())
            {
                if (_recipe is not null)
                    SplitItems(_recipe.Items);

                return;
            }

            var items = await _recipeItemRepository.ListAsync(_recipe.ID);
            _recipe.Items = items;
            SplitItems(items);
        }

        private async Task LoadData(int id)
        {
            try
            {
                IsBusy = true;

                _recipe = await _recipeRepository.GetAsync(id);

                if (_recipe.IsNullOrNew())
                {
                    _errorHandler.HandleError(new Exception($"Recipe with id {id} could not be found."));
                    return;
                }

                Name = _recipe.Name;
                Description = _recipe.Description;
                Author = _recipe.Author;
                PrepTimeMinutes = _recipe.PrepTimeMinutes;
                CookTimeMinutes = _recipe.CookTimeMinutes;
                Servings = _recipe.Servings;
                Calories = _recipe.Calories;
                Protein = _recipe.Protein;
                Carbs = _recipe.Carbs;
                Fat = _recipe.Fat;
                IsFavorite = _recipe.IsFavorite;

                SplitItems(_recipe.Items);

                Icon = Icons.FirstOrDefault(i => i.Icon == _recipe.Icon) ?? Icons.First();

                Categories = await _categoryRepository.ListAsync();
                Category = Categories?.FirstOrDefault(c => c.ID == _recipe.CategoryID);
                CategoryIndex = Categories?.FindIndex(c => c.ID == _recipe.CategoryID) ?? -1;

                var allTags = await _tagRepository.ListAsync();
                foreach (var tag in allTags)
                {
                    tag.IsSelected = _recipe.Tags.Any(t => t.ID == tag.ID);
                }
                AllTags = new(allTags);
                UpdateMacroChart();
            }
            catch (Exception e)
            {
                _errorHandler.HandleError(e);
            }
            finally
            {
                IsBusy = false;
                OnPropertyChanged(nameof(HasCompletedItems));
            }
        }

        [RelayCommand]
        private void AutoCalculateCalories()
        {
            Calories = (Math.Max(0, Protein) * 4) + (Math.Max(0, Carbs) * 4) + (Math.Max(0, Fat) * 9);
        }

        [RelayCommand]
        private async Task LogToday()
        {
            int cals = Calories > 0 ? Calories : (Math.Max(0, Protein) * 4) + (Math.Max(0, Carbs) * 4) + (Math.Max(0, Fat) * 9);
            var entry = new DailyLogEntry
            {
                DateKey = DateTime.Today.ToString("yyyy-MM-dd"),
                RecipeID = _recipe?.ID ?? 0,
                RecipeName = string.IsNullOrWhiteSpace(Name) ? "Custom Meal" : Name.Trim(),
                Calories = cals,
                Protein = Math.Max(0, Protein),
                Carbs = Math.Max(0, Carbs),
                Fat = Math.Max(0, Fat),
                LoggedTime = DateTime.Now.ToString("h:mm tt")
            };

            await _dailyLogRepository.AddAsync(entry);
            await AppShell.DisplayToastAsync($"Logged {entry.RecipeName} to today's macros!");
        }

        [RelayCommand]
        private async Task ToggleFavorite()
        {
            IsFavorite = !IsFavorite;
            if (!_recipe.IsNullOrNew())
            {
                _recipe.IsFavorite = IsFavorite;
                await _recipeRepository.ToggleFavoriteAsync(_recipe.ID, IsFavorite);
            }
            await AppShell.DisplayToastAsync(IsFavorite ? "Saved to favorites" : "Removed from favorites");
        }

        [RelayCommand]
        private async Task ShareRecipe()
        {
            var sb = new StringBuilder();
            sb.AppendLine($"🍽️ {Name} ({Category?.Title ?? "Healthy Recipe"})");
            sb.AppendLine($"by {Author}");
            sb.AppendLine();
            if (!string.IsNullOrWhiteSpace(Description))
            {
                sb.AppendLine(Description);
                sb.AppendLine();
            }
            sb.AppendLine($"🔥 Macros per serving: {Calories} kcal | Protein {Protein}g | Carbs {Carbs}g | Fat {Fat}g");
            sb.AppendLine($"⏱️ Prep: {PrepTimeMinutes}m | Cook: {CookTimeMinutes}m | Servings: {Servings}");

            var selectedTagNames = AllTags.Where(t => t.IsSelected).Select(t => $"#{t.Title.Replace(" ", "")}");
            if (selectedTagNames.Any())
            {
                sb.AppendLine($"🏷️ {string.Join(" ", selectedTagNames)}");
            }

            if (Ingredients.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine("Ingredients:");
                foreach (var ing in Ingredients)
                    sb.AppendLine($"• {ing.Title}");
            }

            if (Steps.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine("Instructions:");
                for (int i = 0; i < Steps.Count; i++)
                    sb.AppendLine($"{i + 1}. {Steps[i].Title}");
            }

            sb.AppendLine();
            sb.AppendLine("Shared via MacroBite");

            await Share.Default.RequestAsync(new ShareTextRequest
            {
                Title = $"Share {Name}",
                Subject = $"{Name} — MacroBite Recipe",
                Text = sb.ToString()
            });
        }

        [RelayCommand]
        private async Task ItemCompleted(RecipeItem item)
        {
            if (item.ID > 0)
                await _recipeItemRepository.SaveItemAsync(item);

            OnPropertyChanged(nameof(HasCompletedItems));
        }

        [RelayCommand]
        private async Task Save()
        {
            if (_recipe is null)
            {
                _errorHandler.HandleError(new Exception("Recipe is null. Cannot save."));
                return;
            }

            if (string.IsNullOrWhiteSpace(Name))
            {
                _errorHandler.HandleError(new Exception("Please enter a recipe name before saving."));
                return;
            }

            bool wasNew = _recipe.IsNullOrNew();

            _recipe.Name = Name.Trim();
            _recipe.Description = Description.Trim();
            _recipe.Author = string.IsNullOrWhiteSpace(Author) ? "MacroBite Kitchen" : Author.Trim();
            _recipe.PrepTimeMinutes = Math.Max(0, PrepTimeMinutes);
            _recipe.CookTimeMinutes = Math.Max(0, CookTimeMinutes);
            _recipe.Servings = Math.Max(1, Servings);
            _recipe.Calories = Calories > 0 ? Calories : (Math.Max(0, Protein) * 4) + (Math.Max(0, Carbs) * 4) + (Math.Max(0, Fat) * 9);
            _recipe.Protein = Math.Max(0, Protein);
            _recipe.Carbs = Math.Max(0, Carbs);
            _recipe.Fat = Math.Max(0, Fat);
            _recipe.IsFavorite = IsFavorite;
            _recipe.CategoryID = Category?.ID ?? 0;
            _recipe.Icon = Icon?.Icon ?? FluentUI.bowl_salad_24_regular;

            await _recipeRepository.SaveItemAsync(_recipe);

            if (wasNew)
            {
                foreach (var tag in AllTags)
                {
                    if (tag.IsSelected)
                    {
                        await _tagRepository.SaveItemAsync(tag, _recipe.ID);
                    }
                }
            }

            foreach (var item in _recipe.Items)
            {
                if (item.ID == 0)
                {
                    item.RecipeID = _recipe.ID;
                    await _recipeItemRepository.SaveItemAsync(item);
                }
            }

            await Shell.Current.GoToAsync("..");
            await AppShell.DisplayToastAsync("Recipe saved!");
        }

        [RelayCommand]
        private Task AddIngredient() => NavigateToNewItem(isStep: false);

        [RelayCommand]
        private Task AddStep() => NavigateToNewItem(isStep: true);

        private async Task NavigateToNewItem(bool isStep)
        {
            if (_recipe is null)
            {
                _errorHandler.HandleError(new Exception("Recipe is null. Cannot add item."));
                return;
            }

            await Shell.Current.GoToAsync("recipeitem",
                new ShellNavigationQueryParameters
                {
                    { RecipeItemDetailPageModel.RecipeQueryKey, _recipe },
                    { RecipeItemDetailPageModel.IsStepQueryKey, isStep }
                });
        }

        [RelayCommand]
        private async Task Delete()
        {
            if (_recipe.IsNullOrNew())
            {
                await Shell.Current.GoToAsync("..");
                return;
            }

            await _recipeRepository.DeleteItemAsync(_recipe);
            await Shell.Current.GoToAsync("..");
            await AppShell.DisplayToastAsync("Recipe deleted");
        }

        [RelayCommand]
        private Task NavigateToItem(RecipeItem item) =>
            Shell.Current.GoToAsync($"recipeitem?id={item.ID}");

        [RelayCommand]
        private async Task ToggleTag(Tag tag)
        {
            tag.IsSelected = !tag.IsSelected;

            if (!_recipe.IsNullOrNew())
            {
                if (tag.IsSelected)
                {
                    await _tagRepository.SaveItemAsync(tag, _recipe.ID);
                }
                else
                {
                    await _tagRepository.DeleteItemAsync(tag, _recipe.ID);
                }
            }

            AllTags = new(AllTags);
        }

        [RelayCommand]
        private async Task CleanCompletedItems()
        {
            if (_recipe is null)
                return;

            var completedItems = _recipe.Items.Where(i => i.IsCompleted).ToArray();
            foreach (var item in completedItems)
            {
                item.IsCompleted = false;
                if (item.ID > 0)
                    await _recipeItemRepository.SaveItemAsync(item);
            }

            SplitItems(_recipe.Items);
            await AppShell.DisplayToastAsync("Checklist reset!");
        }
    }
}
