using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MacroBite.Data;
using MacroBite.Models;
using MacroBite.Services;

namespace MacroBite.PageModels
{
    public partial class RecipeItemDetailPageModel : ObservableObject, IQueryAttributable
    {
        public const string RecipeQueryKey = "recipe";
        public const string IsStepQueryKey = "isStep";

        private RecipeItem? _item;
        private bool _canDelete;
        private readonly RecipeRepository _recipeRepository;
        private readonly RecipeItemRepository _recipeItemRepository;
        private readonly ModalErrorHandler _errorHandler;

        [ObservableProperty]
        private string _title = string.Empty;

        [ObservableProperty]
        private bool _isCompleted;

        [ObservableProperty]
        private bool _isStep;

        [ObservableProperty]
        private List<Recipe> _recipes = [];

        [ObservableProperty]
        private Recipe? _recipe;

        [ObservableProperty]
        private int _selectedRecipeIndex = -1;

        [ObservableProperty]
        private bool _isExistingRecipe;

        public string PageTitle => IsStep ? "Cooking Step" : "Ingredient";
        public string InputHint => IsStep ? "Step instruction" : "Ingredient & amount (e.g. 200g chicken breast)";

        public RecipeItemDetailPageModel(
            RecipeRepository recipeRepository,
            RecipeItemRepository recipeItemRepository,
            ModalErrorHandler errorHandler)
        {
            _recipeRepository = recipeRepository;
            _recipeItemRepository = recipeItemRepository;
            _errorHandler = errorHandler;
        }

        partial void OnIsStepChanged(bool value)
        {
            OnPropertyChanged(nameof(PageTitle));
            OnPropertyChanged(nameof(InputHint));
        }

        public void ApplyQueryAttributes(IDictionary<string, object> query)
        {
            LoadItemAsync(query).FireAndForgetSafeAsync(_errorHandler);
        }

        private async Task LoadItemAsync(IDictionary<string, object> query)
        {
            if (query.TryGetValue(RecipeQueryKey, out var recipe))
                Recipe = (Recipe)recipe;

            if (query.TryGetValue(IsStepQueryKey, out var isStepObj) && isStepObj is bool isStepVal)
                IsStep = isStepVal;

            int itemId = 0;

            if (query.ContainsKey("id"))
            {
                itemId = Convert.ToInt32(query["id"]);
                _item = await _recipeItemRepository.GetAsync(itemId);

                if (_item is null)
                {
                    _errorHandler.HandleError(new Exception($"Recipe item id {itemId} isn't valid."));
                    return;
                }

                Recipe = await _recipeRepository.GetAsync(_item.RecipeID);
            }
            else
            {
                _item = new RecipeItem { IsStep = IsStep };
            }

            if (Recipe?.ID == 0)
            {
                IsExistingRecipe = false;
            }
            else
            {
                Recipes = await _recipeRepository.ListAsync();
                IsExistingRecipe = true;
            }

            if (Recipe is not null)
                SelectedRecipeIndex = Recipes.FindIndex(r => r.ID == Recipe.ID);
            else if (_item?.RecipeID > 0)
                SelectedRecipeIndex = Recipes.FindIndex(r => r.ID == _item.RecipeID);

            if (itemId > 0)
            {
                if (_item is null)
                {
                    _errorHandler.HandleError(new Exception($"Item with id {itemId} could not be found."));
                    return;
                }

                Title = _item.Title;
                IsCompleted = _item.IsCompleted;
                IsStep = _item.IsStep;
                CanDelete = true;
            }
            else
            {
                _item = new RecipeItem
                {
                    RecipeID = Recipe?.ID ?? 0,
                    IsStep = IsStep
                };
            }
        }

        public bool CanDelete
        {
            get => _canDelete;
            set
            {
                _canDelete = value;
                DeleteCommand.NotifyCanExecuteChanged();
            }
        }

        [RelayCommand]
        private async Task Save()
        {
            if (_item is null)
            {
                _errorHandler.HandleError(new Exception("Item is null. Could not be saved."));
                return;
            }

            if (string.IsNullOrWhiteSpace(Title))
            {
                _errorHandler.HandleError(new Exception("Please enter text before saving."));
                return;
            }

            _item.Title = Title.Trim();
            _item.IsStep = IsStep;
            _item.IsCompleted = IsCompleted;

            int recipeId = Recipe?.ID ?? 0;

            if (Recipes.Count > SelectedRecipeIndex && SelectedRecipeIndex >= 0)
                _item.RecipeID = recipeId = Recipes[SelectedRecipeIndex].ID;

            if (Recipe?.ID == recipeId && !Recipe.Items.Contains(_item))
                Recipe.Items.Add(_item);

            if (_item.RecipeID > 0)
                await _recipeItemRepository.SaveItemAsync(_item);

            await Shell.Current.GoToAsync("..?refresh=true");
            await AppShell.DisplayToastAsync(IsStep ? "Step saved" : "Ingredient saved");
        }

        [RelayCommand(CanExecute = nameof(CanDelete))]
        private async Task Delete()
        {
            if (_item is null || Recipe is null)
            {
                _errorHandler.HandleError(new Exception("Item is null. Could not be deleted."));
                return;
            }

            if (Recipe.Items.Contains(_item))
                Recipe.Items.Remove(_item);

            if (_item.ID > 0)
                await _recipeItemRepository.DeleteItemAsync(_item);

            await Shell.Current.GoToAsync("..?refresh=true");
            await AppShell.DisplayToastAsync(IsStep ? "Step deleted" : "Ingredient deleted");
        }
    }
}
