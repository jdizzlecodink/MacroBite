using System.Collections.ObjectModel;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MacroBite.Data;
using MacroBite.Models;
using MacroBite.Pages.Modals;
using MacroBite.Services;

namespace MacroBite.PageModels
{
    public partial class RecipeDetailPageModel : ObservableObject, IQueryAttributable, IRecipeItemPageModel
    {
        private Recipe? _recipe;
        private bool _isInitialized;
        private bool _isLoadingData;
        private bool _isSyncingCalories;

        private readonly RecipeRepository _recipeRepository;
        private readonly RecipeItemRepository _recipeItemRepository;
        private readonly CategoryRepository _categoryRepository;
        private readonly TagRepository _tagRepository;
        private readonly DailyLogRepository _dailyLogRepository;
        private readonly ShoppingListRepository _shoppingListRepository;
        private readonly RatingRepository _ratingRepository;
        private readonly FollowRepository _followRepository;
        private readonly AuthService _authService;
        private readonly ModalErrorHandler _errorHandler;

        [ObservableProperty]
        private string _name = string.Empty;

        [ObservableProperty]
        private string _description = string.Empty;

        [ObservableProperty]
        private string _author = "MacroBite Kitchen";

        [ObservableProperty]
        private string _imagePath = string.Empty;

        [ObservableProperty]
        private string _prepTimeText = "10";

        [ObservableProperty]
        private string _cookTimeText = "15";

        [ObservableProperty]
        private string _servingsText = "2";

        [ObservableProperty]
        private int _calories;

        [ObservableProperty]
        private int _protein;

        [ObservableProperty]
        private int _carbs;

        [ObservableProperty]
        private int _fat;

        [ObservableProperty]
        private string _caloriesText = "0";

        [ObservableProperty]
        private string _proteinText = "0";

        [ObservableProperty]
        private string _carbsText = "0";

        [ObservableProperty]
        private string _fatText = "0";

        [ObservableProperty]
        private bool _isFavorite;

        [ObservableProperty]
        private bool _canEdit = true;

        [ObservableProperty]
        private bool _isSavedRecipe;

        // Follow Author
        [ObservableProperty]
        private bool _canFollowAuthor;

        [ObservableProperty]
        private bool _isFollowingAuthor;

        // Public Rating System
        [ObservableProperty]
        private double _averageRating;

        [ObservableProperty]
        private int _ratingCount;

        [ObservableProperty]
        private int _selectedStars = 5;

        [ObservableProperty]
        private string _reviewComment = string.Empty;

        [ObservableProperty]
        private ObservableCollection<RecipeRating> _ratings = [];

        [ObservableProperty]
        private ObservableCollection<RecipeItem> _ingredients = [];

        [ObservableProperty]
        private ObservableCollection<RecipeItem> _steps = [];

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
            new IconData { Icon = FluentUI.bowl_salad_24_regular, Description = "Salad Bowl", IsSelected = true },
            new IconData { Icon = FluentUI.food_chicken_leg_24_regular, Description = "Chicken & Poultry" },
            new IconData { Icon = FluentUI.food_fish_24_regular, Description = "Seafood & Fish" },
            new IconData { Icon = FluentUI.food_egg_24_regular, Description = "Breakfast & Eggs" },
            new IconData { Icon = FluentUI.food_apple_24_regular, Description = "Fruit & Sweets" },
            new IconData { Icon = FluentUI.food_carrot_24_regular, Description = "Veggie Dish" },
            new IconData { Icon = FluentUI.food_grains_24_regular, Description = "Grains & Oats" },
            new IconData { Icon = FluentUI.drink_to_go_24_regular, Description = "Smoothie & Shake" },
            new IconData { Icon = FluentUI.food_24_regular, Description = "Meal" }
        ];

        public bool IsReadOnly => !CanEdit;
        public bool HasImage => !string.IsNullOrWhiteSpace(ImagePath) && File.Exists(ImagePath);
        public bool HasNoImage => !HasImage;
        public bool HasNoIngredients => Ingredients.Count == 0;
        public bool HasNoSteps => Steps.Count == 0;
        public bool HasRatings => Ratings.Count > 0;
        public bool HasNoRatings => Ratings.Count == 0;

        public string RatingSummaryDisplay => RatingCount > 0
            ? $"★ {AverageRating:0.0} ({RatingCount} {(RatingCount == 1 ? "rating" : "ratings")})"
            : "No ratings yet — be the first!";

        public string FollowAuthorButtonText => IsFollowingAuthor ? "Following" : "+ Follow Chef";

        public bool Star1Filled => SelectedStars >= 1;
        public bool Star2Filled => SelectedStars >= 2;
        public bool Star3Filled => SelectedStars >= 3;
        public bool Star4Filled => SelectedStars >= 4;
        public bool Star5Filled => SelectedStars >= 5;

        public bool HasCompletedItems
            => _recipe?.Items.Any(i => i.IsCompleted) ?? false;

        public string FavoriteLabel => IsFavorite ? "Liked" : "Like";

        public RecipeDetailPageModel(
            RecipeRepository recipeRepository,
            RecipeItemRepository recipeItemRepository,
            CategoryRepository categoryRepository,
            TagRepository tagRepository,
            DailyLogRepository dailyLogRepository,
            ShoppingListRepository shoppingListRepository,
            RatingRepository ratingRepository,
            FollowRepository followRepository,
            AuthService authService,
            ModalErrorHandler errorHandler)
        {
            _recipeRepository = recipeRepository;
            _recipeItemRepository = recipeItemRepository;
            _categoryRepository = categoryRepository;
            _tagRepository = tagRepository;
            _dailyLogRepository = dailyLogRepository;
            _shoppingListRepository = shoppingListRepository;
            _ratingRepository = ratingRepository;
            _followRepository = followRepository;
            _authService = authService;
            _errorHandler = errorHandler;
            _icon = _icons.First();
            UpdateMacroChart();
        }

        partial void OnCanEditChanged(bool value) => OnPropertyChanged(nameof(IsReadOnly));
        partial void OnIsFavoriteChanged(bool value) => OnPropertyChanged(nameof(FavoriteLabel));
        partial void OnIsFollowingAuthorChanged(bool value) => OnPropertyChanged(nameof(FollowAuthorButtonText));

        partial void OnImagePathChanged(string value)
        {
            OnPropertyChanged(nameof(HasImage));
            OnPropertyChanged(nameof(HasNoImage));
        }

        partial void OnSelectedStarsChanged(int value)
        {
            OnPropertyChanged(nameof(Star1Filled));
            OnPropertyChanged(nameof(Star2Filled));
            OnPropertyChanged(nameof(Star3Filled));
            OnPropertyChanged(nameof(Star4Filled));
            OnPropertyChanged(nameof(Star5Filled));
        }

        partial void OnProteinTextChanged(string value)
        {
            if (_isLoadingData) return;
            Protein = ParseNonNegativeInt(value);
            RecalculateCaloriesFromMacros();
        }

        partial void OnCarbsTextChanged(string value)
        {
            if (_isLoadingData) return;
            Carbs = ParseNonNegativeInt(value);
            RecalculateCaloriesFromMacros();
        }

        partial void OnFatTextChanged(string value)
        {
            if (_isLoadingData) return;
            Fat = ParseNonNegativeInt(value);
            RecalculateCaloriesFromMacros();
        }

        partial void OnCaloriesTextChanged(string value)
        {
            if (_isLoadingData || _isSyncingCalories) return;
            Calories = ParseNonNegativeInt(value);
        }

        private static int ParseNonNegativeInt(string? text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return 0;

            return int.TryParse(text.Trim(), out var parsed) ? Math.Max(0, parsed) : 0;
        }

        private void RecalculateCaloriesFromMacros()
        {
            int calculated = (Math.Max(0, Protein) * 4) + (Math.Max(0, Carbs) * 4) + (Math.Max(0, Fat) * 9);
            _isSyncingCalories = true;
            try
            {
                Calories = calculated;
                CaloriesText = calculated.ToString();
            }
            finally
            {
                _isSyncingCalories = false;
            }

            UpdateMacroChart();
        }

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
            var ingredientsList = items.Where(i => !i.IsStep).ToList();
            var stepsList = items.Where(i => i.IsStep).ToList();
            for (int i = 0; i < stepsList.Count; i++)
                stepsList[i].DisplayOrder = i + 1;

            MainThread.BeginInvokeOnMainThread(() =>
            {
                Ingredients = new ObservableCollection<RecipeItem>(ingredientsList);
                Steps = new ObservableCollection<RecipeItem>(stepsList);
                OnPropertyChanged(nameof(HasNoIngredients));
                OnPropertyChanged(nameof(HasNoSteps));
                OnPropertyChanged(nameof(HasCompletedItems));
            });
        }

        private void SetSelectedIcon(IconData chosen)
        {
            foreach (var item in Icons)
                item.IsSelected = ReferenceEquals(item, chosen);

            Icon = chosen;
        }

        public void ApplyQueryAttributes(IDictionary<string, object> query)
        {
            if (query.ContainsKey("id"))
            {
                int id = Convert.ToInt32(query["id"]);
                if (_isInitialized && _recipe?.ID == id)
                    return;

                _isInitialized = true;
                LoadData(id).FireAndForgetSafeAsync(_errorHandler);
            }
            else
            {
                if (_isInitialized)
                    return;

                _isInitialized = true;
                Task.WhenAll(LoadCategories(), LoadTags()).FireAndForgetSafeAsync(_errorHandler);
                _recipe = new()
                {
                    OwnerUserID = _authService.CurrentUser?.ID ?? 0,
                    Author = _authService.CurrentUser?.DisplayName ?? "MacroBite Kitchen",
                    PrepTimeMinutes = 10,
                    CookTimeMinutes = 15,
                    Servings = 2,
                    Tags = [],
                    Items = []
                };
                Author = _recipe.Author;
                CanEdit = true;
                IsSavedRecipe = false;
                CanFollowAuthor = false;
                SetSelectedIcon(Icons.First());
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

        private async Task LoadRatingsAsync(int recipeId)
        {
            var list = await _ratingRepository.ListByRecipeAsync(recipeId);
            Ratings = new ObservableCollection<RecipeRating>(list);
            RatingCount = list.Count;
            AverageRating = list.Count > 0 ? list.Average(r => r.Stars) : 0;

            int userId = _authService.CurrentUser?.ID ?? 0;
            var myRating = list.FirstOrDefault(r => r.UserID == userId);
            if (myRating is not null)
            {
                SelectedStars = myRating.Stars;
                ReviewComment = myRating.Comment;
            }

            OnPropertyChanged(nameof(HasRatings));
            OnPropertyChanged(nameof(HasNoRatings));
            OnPropertyChanged(nameof(RatingSummaryDisplay));
        }

        private async Task LoadData(int id)
        {
            try
            {
                IsBusy = true;
                _isLoadingData = true;

                int currentUserId = _authService.CurrentUser?.ID ?? 0;
                _recipe = await _recipeRepository.GetAsync(id, currentUserId);

                if (_recipe.IsNullOrNew())
                {
                    _errorHandler.HandleError(new Exception($"Recipe with id {id} could not be found."));
                    return;
                }

                IsSavedRecipe = true;
                CanEdit = _authService.CanEditRecipe(_recipe);
                CanFollowAuthor = _recipe.OwnerUserID > 0 && _recipe.OwnerUserID != currentUserId;
                if (CanFollowAuthor)
                    IsFollowingAuthor = await _followRepository.IsFollowingAsync(currentUserId, _recipe.OwnerUserID);

                Name = _recipe.Name;
                Description = _recipe.Description;
                Author = _recipe.Author;
                ImagePath = _recipe.ImagePath;
                PrepTimeText = _recipe.PrepTimeMinutes.ToString();
                CookTimeText = _recipe.CookTimeMinutes.ToString();
                ServingsText = _recipe.Servings.ToString();

                Protein = _recipe.Protein;
                Carbs = _recipe.Carbs;
                Fat = _recipe.Fat;
                Calories = _recipe.Calories;

                ProteinText = _recipe.Protein.ToString();
                CarbsText = _recipe.Carbs.ToString();
                FatText = _recipe.Fat.ToString();
                CaloriesText = _recipe.Calories.ToString();

                IsFavorite = _recipe.IsFavorite;

                SplitItems(_recipe.Items);

                var matchedIcon = Icons.FirstOrDefault(i => i.Icon == _recipe.Icon) ?? Icons.First();
                SetSelectedIcon(matchedIcon);

                Categories = await _categoryRepository.ListAsync();
                Category = Categories?.FirstOrDefault(c => c.ID == _recipe.CategoryID);
                CategoryIndex = Categories?.FindIndex(c => c.ID == _recipe.CategoryID) ?? -1;

                var allTags = await _tagRepository.ListAsync();
                foreach (var tag in allTags)
                    tag.IsSelected = _recipe.Tags.Any(t => t.ID == tag.ID);
                AllTags = new(allTags);

                await LoadRatingsAsync(_recipe.ID);
                UpdateMacroChart();
            }
            catch (Exception e)
            {
                _errorHandler.HandleError(e);
            }
            finally
            {
                _isLoadingData = false;
                IsBusy = false;
                OnPropertyChanged(nameof(HasCompletedItems));
            }
        }

        [RelayCommand]
        private async Task PickRecipePhoto()
        {
            if (!CanEdit) return;

            try
            {
                var photo = await MediaPicker.Default.PickPhotoAsync(new MediaPickerOptions
                {
                    Title = "Choose a recipe photo"
                });

                if (photo is null)
                    return;

                var photosDir = Path.Combine(FileSystem.AppDataDirectory, "recipe_photos");
                Directory.CreateDirectory(photosDir);

                var ext = Path.GetExtension(photo.FileName);
                if (string.IsNullOrWhiteSpace(ext))
                    ext = ".jpg";

                var destFile = Path.Combine(photosDir, $"recipe_{DateTime.UtcNow.Ticks}{ext}");
                await using var sourceStream = await photo.OpenReadAsync();
                await using var destStream = File.OpenWrite(destFile);
                await sourceStream.CopyToAsync(destStream);

                ImagePath = destFile;
            }
            catch (Exception ex)
            {
                _errorHandler.HandleError(ex);
            }
        }

        [RelayCommand]
        private void RemoveRecipePhoto()
        {
            if (!CanEdit) return;
            ImagePath = string.Empty;
        }

        [RelayCommand]
        private async Task ToggleFollowAuthor()
        {
            if (_recipe is null || !CanFollowAuthor) return;

            int currentUserId = _authService.CurrentUser?.ID ?? 0;
            if (currentUserId <= 0) return;

            if (IsFollowingAuthor)
            {
                await _followRepository.UnfollowAsync(currentUserId, _recipe.OwnerUserID);
                IsFollowingAuthor = false;
                await AppShell.DisplayToastAsync($"Unfollowed {Author}");
            }
            else
            {
                await _followRepository.FollowAsync(currentUserId, _recipe.OwnerUserID);
                IsFollowingAuthor = true;
                await AppShell.DisplayToastAsync($"Following {Author}! Their recipes will appear in your Feed.");
            }
        }

        [RelayCommand]
        private void SetRatingStars(string starsText)
        {
            if (int.TryParse(starsText, out var stars))
                SelectedStars = Math.Clamp(stars, 1, 5);
        }

        [RelayCommand]
        private async Task SubmitRating()
        {
            if (_recipe is null || _recipe.ID <= 0)
            {
                await Shell.Current.DisplayAlert("Save First", "Save the recipe before submitting ratings.", "OK");
                return;
            }

            var user = _authService.CurrentUser;
            if (user is null) return;

            var rating = new RecipeRating
            {
                RecipeID = _recipe.ID,
                UserID = user.ID,
                UserDisplayName = user.DisplayName,
                Stars = Math.Clamp(SelectedStars, 1, 5),
                Comment = (ReviewComment ?? string.Empty).Trim(),
                CreatedAt = DateTime.UtcNow.ToString("yyyy-MM-dd")
            };

            await _ratingRepository.SaveRatingAsync(rating);
            await LoadRatingsAsync(_recipe.ID);
            await Shell.Current.DisplayAlert("Rating Saved", $"You rated \"{Name}\" {SelectedStars}/5 stars!", "OK");
        }

        [RelayCommand]
        private async Task AddIngredientsToShoppingList()
        {
            int userId = _authService.CurrentUser?.ID ?? 0;
            if (userId <= 0) return;

            var currentIngredients = Ingredients.Where(i => !string.IsNullOrWhiteSpace(i.Title)).ToList();
            if (currentIngredients.Count == 0)
            {
                await Shell.Current.DisplayAlert("No Ingredients", "Add ingredients to this recipe first before sending them to your Shopping List.", "OK");
                return;
            }

            int added = 0;
            foreach (var ing in currentIngredients)
            {
                await _shoppingListRepository.AddItemAsync(new ShoppingListItem
                {
                    UserID = userId,
                    RecipeID = _recipe?.ID ?? 0,
                    RecipeName = string.IsNullOrWhiteSpace(Name) ? "Recipe" : Name.Trim(),
                    Title = ing.Title,
                    IsChecked = false
                });
                added++;
            }

            await Shell.Current.DisplayAlert("Added to Shopping List", $"Added {added} {(added == 1 ? "ingredient" : "ingredients")} to your Shopping List!", "OK");
        }

        [RelayCommand]
        private void SelectIcon(IconData selected)
        {
            if (!CanEdit) return;
            SetSelectedIcon(selected);
        }

        [RelayCommand]
        private void AutoCalculateCalories() => RecalculateCaloriesFromMacros();

        [RelayCommand]
        private async Task LogToday()
        {
            int userId = _authService.CurrentUser?.ID ?? 0;
            int cals = Calories > 0 ? Calories : (Math.Max(0, Protein) * 4) + (Math.Max(0, Carbs) * 4) + (Math.Max(0, Fat) * 9);
            var entry = new DailyLogEntry
            {
                UserID = userId,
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
            int userId = _authService.CurrentUser?.ID ?? 0;
            if (_recipe is null || _recipe.ID <= 0 || userId <= 0)
            {
                IsFavorite = !IsFavorite;
                return;
            }

            IsFavorite = await _recipeRepository.ToggleFavoriteAsync(userId, _recipe.ID);
            await AppShell.DisplayToastAsync(IsFavorite ? "Liked recipe" : "Removed like");
        }

        [RelayCommand]
        private async Task ShareRecipe()
        {
            var sb = new StringBuilder();
            sb.AppendLine($"🍽️ {Name} ({Category?.Title ?? "Healthy Recipe"})");
            sb.AppendLine($"by {Author}");
            if (RatingCount > 0)
                sb.AppendLine($"★ {AverageRating:0.0} ({RatingCount} ratings)");
            sb.AppendLine();
            if (!string.IsNullOrWhiteSpace(Description))
            {
                sb.AppendLine(Description);
                sb.AppendLine();
            }
            sb.AppendLine($"🔥 Macros per serving: {Calories} kcal | Protein {Protein}g | Carbs {Carbs}g | Fat {Fat}g");
            sb.AppendLine($"⏱️ Prep: {ParseNonNegativeInt(PrepTimeText)}m | Cook: {ParseNonNegativeInt(CookTimeText)}m | Servings: {Math.Max(1, ParseNonNegativeInt(ServingsText))}");

            var selectedTagNames = AllTags.Where(t => t.IsSelected).Select(t => $"#{t.Title.Replace(" ", "")}");
            if (selectedTagNames.Any())
                sb.AppendLine($"🏷️ {string.Join(" ", selectedTagNames)}");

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
            if (!CanEdit)
            {
                await Shell.Current.DisplayAlert("Permission Required", "Only the recipe owner or an Admin can edit this recipe.", "OK");
                return;
            }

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

            if (wasNew && _recipe.OwnerUserID == 0)
                _recipe.OwnerUserID = _authService.CurrentUser?.ID ?? 0;

            _recipe.Name = Name.Trim();
            _recipe.Description = Description.Trim();
            _recipe.ImagePath = ImagePath ?? string.Empty;
            _recipe.Author = string.IsNullOrWhiteSpace(Author)
                ? (_authService.CurrentUser?.DisplayName ?? "MacroBite Kitchen")
                : Author.Trim();
            _recipe.PrepTimeMinutes = ParseNonNegativeInt(PrepTimeText);
            _recipe.CookTimeMinutes = ParseNonNegativeInt(CookTimeText);
            _recipe.Servings = Math.Max(1, ParseNonNegativeInt(ServingsText));
            _recipe.Protein = Math.Max(0, Protein);
            _recipe.Carbs = Math.Max(0, Carbs);
            _recipe.Fat = Math.Max(0, Fat);
            _recipe.Calories = Math.Max(0, Calories);
            _recipe.CategoryID = Category?.ID ?? 0;
            _recipe.Icon = Icon?.Icon ?? FluentUI.bowl_salad_24_regular;

            await _recipeRepository.SaveItemAsync(_recipe);

            if (wasNew)
            {
                foreach (var tag in AllTags)
                {
                    if (tag.IsSelected)
                        await _tagRepository.SaveItemAsync(tag, _recipe.ID);
                }

                if (IsFavorite && _authService.CurrentUser is not null)
                    await _recipeRepository.ToggleFavoriteAsync(_authService.CurrentUser.ID, _recipe.ID);
            }

            foreach (var item in _recipe.Items)
            {
                if (item.ID == 0)
                {
                    item.RecipeID = _recipe.ID;
                    await _recipeItemRepository.SaveItemAsync(item);
                }
            }

            // When creating a new recipe, go directly to My Recipes so the user sees it right where they expect!
            if (wasNew)
                await Shell.Current.GoToAsync("//myrecipes");
            else
                await Shell.Current.GoToAsync("..");

            await AppShell.DisplayToastAsync("Recipe saved to My Recipes!");
        }

        [RelayCommand]
        private async Task AddIngredient()
        {
            if (!CanEdit || _recipe is null)
                return;

            var result = await IngredientModalPage.ShowAsync();
            if (result.Action != ItemModalAction.Confirmed || string.IsNullOrWhiteSpace(result.Text))
                return;

            var item = new RecipeItem
            {
                Title = result.Text,
                IsStep = false,
                IsCompleted = false,
                RecipeID = _recipe.ID
            };

            if (_recipe.ID > 0)
                await _recipeItemRepository.SaveItemAsync(item);

            _recipe.Items.Add(item);
            SplitItems(_recipe.Items);
        }

        [RelayCommand]
        private async Task AddStep()
        {
            if (!CanEdit || _recipe is null)
                return;

            var result = await StepModalPage.ShowAsync(Steps.Count + 1);
            if (result.Action != ItemModalAction.Confirmed || string.IsNullOrWhiteSpace(result.Text))
                return;

            var item = new RecipeItem
            {
                Title = result.Text,
                IsStep = true,
                IsCompleted = false,
                RecipeID = _recipe.ID
            };

            if (_recipe.ID > 0)
                await _recipeItemRepository.SaveItemAsync(item);

            _recipe.Items.Add(item);
            SplitItems(_recipe.Items);
        }

        [RelayCommand]
        private async Task NavigateToItem(RecipeItem item)
        {
            if (!CanEdit || _recipe is null)
                return;

            if (item.IsStep)
            {
                int stepNum = Math.Max(1, Steps.IndexOf(item) + 1);
                var result = await StepModalPage.ShowAsync(stepNum, existingItem: item, allowDelete: true);
                if (result.Action == ItemModalAction.Confirmed && !string.IsNullOrWhiteSpace(result.Text))
                {
                    item.Title = result.Text;
                    if (item.ID > 0)
                        await _recipeItemRepository.SaveItemAsync(item);
                    SplitItems(_recipe.Items);
                }
                else if (result.Action == ItemModalAction.Deleted)
                {
                    _recipe.Items.Remove(item);
                    if (item.ID > 0)
                        await _recipeItemRepository.DeleteItemAsync(item);
                    SplitItems(_recipe.Items);
                }
            }
            else
            {
                var result = await IngredientModalPage.ShowAsync(existingItem: item, allowDelete: true);
                if (result.Action == ItemModalAction.Confirmed && !string.IsNullOrWhiteSpace(result.Text))
                {
                    item.Title = result.Text;
                    if (item.ID > 0)
                        await _recipeItemRepository.SaveItemAsync(item);
                    SplitItems(_recipe.Items);
                }
                else if (result.Action == ItemModalAction.Deleted)
                {
                    _recipe.Items.Remove(item);
                    if (item.ID > 0)
                        await _recipeItemRepository.DeleteItemAsync(item);
                    SplitItems(_recipe.Items);
                }
            }
        }

        [RelayCommand]
        private async Task Delete()
        {
            if (!CanEdit)
            {
                await Shell.Current.DisplayAlert("Permission Required", "Only the recipe owner or an Admin can delete this recipe.", "OK");
                return;
            }

            if (_recipe.IsNullOrNew())
            {
                await Shell.Current.GoToAsync("..");
                return;
            }

            bool confirmed = await Shell.Current.DisplayAlert("Delete Recipe", $"Delete \"{_recipe.Name}\"?", "Delete", "Cancel");
            if (!confirmed)
                return;

            await _recipeRepository.DeleteItemAsync(_recipe);
            await Shell.Current.GoToAsync("..");
            await AppShell.DisplayToastAsync("Recipe deleted");
        }

        [RelayCommand]
        private async Task ToggleTag(Tag tag)
        {
            if (!CanEdit) return;

            tag.IsSelected = !tag.IsSelected;

            if (!_recipe.IsNullOrNew())
            {
                if (tag.IsSelected)
                    await _tagRepository.SaveItemAsync(tag, _recipe.ID);
                else
                    await _tagRepository.DeleteItemAsync(tag, _recipe.ID);
            }

            AllTags = new(AllTags);
        }

        [RelayCommand]
        private async Task CleanCompletedItems()
        {
            if (_recipe is null) return;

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
