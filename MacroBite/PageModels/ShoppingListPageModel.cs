using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MacroBite.Data;
using MacroBite.Models;
using MacroBite.Services;

namespace MacroBite.PageModels
{
    public partial class ShoppingListPageModel : ObservableObject
    {
        private readonly ShoppingListRepository _shoppingListRepository;
        private readonly AuthService _authService;
        private readonly ModalErrorHandler _errorHandler;

        [ObservableProperty]
        private ObservableCollection<ShoppingListItem> _items = [];

        [ObservableProperty]
        private string _newItemText = string.Empty;

        public bool HasItems => Items.Count > 0;
        public bool HasNoItems => Items.Count == 0;
        public bool HasCheckedItems => Items.Any(i => i.IsChecked);

        public string SummaryText
        {
            get
            {
                int remaining = Items.Count(i => !i.IsChecked);
                int checkedCount = Items.Count(i => i.IsChecked);
                return $"{remaining} to buy  •  {checkedCount} checked";
            }
        }

        public ShoppingListPageModel(
            ShoppingListRepository shoppingListRepository,
            AuthService authService,
            ModalErrorHandler errorHandler)
        {
            _shoppingListRepository = shoppingListRepository;
            _authService = authService;
            _errorHandler = errorHandler;
        }

        private void NotifySummaryChanged()
        {
            OnPropertyChanged(nameof(HasItems));
            OnPropertyChanged(nameof(HasNoItems));
            OnPropertyChanged(nameof(HasCheckedItems));
            OnPropertyChanged(nameof(SummaryText));
        }

        [RelayCommand]
        private async Task Appearing()
        {
            try
            {
                await LoadAsync();
            }
            catch (Exception ex)
            {
                _errorHandler.HandleError(ex);
            }
        }

        private async Task LoadAsync()
        {
            int userId = _authService.CurrentUser?.ID ?? 0;
            var list = await _shoppingListRepository.ListByUserAsync(userId);
            Items = new ObservableCollection<ShoppingListItem>(list);
            NotifySummaryChanged();
        }

        [RelayCommand]
        private async Task AddCustomItem()
        {
            var text = (NewItemText ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(text))
                return;

            int userId = _authService.CurrentUser?.ID ?? 0;
            var item = new ShoppingListItem
            {
                UserID = userId,
                RecipeID = 0,
                RecipeName = string.Empty,
                Title = text,
                IsChecked = false
            };

            await _shoppingListRepository.AddItemAsync(item);
            Items.Insert(0, item);
            NewItemText = string.Empty;
            NotifySummaryChanged();
        }

        [RelayCommand]
        private async Task ToggleItemChecked(ShoppingListItem item)
        {
            await _shoppingListRepository.UpdateCheckedAsync(item.ID, item.IsChecked);
            NotifySummaryChanged();
        }

        [RelayCommand]
        private async Task DeleteItem(ShoppingListItem item)
        {
            await _shoppingListRepository.DeleteAsync(item.ID);
            Items.Remove(item);
            NotifySummaryChanged();
        }

        [RelayCommand]
        private async Task ClearChecked()
        {
            int userId = _authService.CurrentUser?.ID ?? 0;
            await _shoppingListRepository.ClearCheckedAsync(userId);
            await LoadAsync();
            await AppShell.DisplayToastAsync("Checked items cleared");
        }

        [RelayCommand]
        private async Task ClearAll()
        {
            if (Items.Count == 0) return;

            bool confirmed = await Shell.Current.DisplayAlert(
                "Clear Shopping List",
                "Remove all items from your shopping list?",
                "Clear All",
                "Cancel");

            if (!confirmed) return;

            int userId = _authService.CurrentUser?.ID ?? 0;
            await _shoppingListRepository.ClearAllForUserAsync(userId);
            Items.Clear();
            NotifySummaryChanged();
        }
    }
}
