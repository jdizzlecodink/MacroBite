using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MacroBite.Data;
using MacroBite.Models;
using MacroBite.Services;

namespace MacroBite.PageModels
{
    public partial class AdminPageModel : ObservableObject
    {
        private readonly UserRepository _userRepository;
        private readonly RecipeRepository _recipeRepository;
        private readonly DailyLogRepository _dailyLogRepository;
        private readonly AuthService _authService;
        private readonly ModalErrorHandler _errorHandler;

        [ObservableProperty]
        private List<UserAccount> _users = [];

        [ObservableProperty]
        private List<Recipe> _recipes = [];

        [ObservableProperty]
        private int _totalUsers;

        [ObservableProperty]
        private int _adminCount;

        [ObservableProperty]
        private int _generalUserCount;

        [ObservableProperty]
        private int _totalRecipes;

        public AdminPageModel(
            UserRepository userRepository,
            RecipeRepository recipeRepository,
            DailyLogRepository dailyLogRepository,
            AuthService authService,
            ModalErrorHandler errorHandler)
        {
            _userRepository = userRepository;
            _recipeRepository = recipeRepository;
            _dailyLogRepository = dailyLogRepository;
            _authService = authService;
            _errorHandler = errorHandler;
        }

        [RelayCommand]
        private async Task Appearing()
        {
            try
            {
                if (!_authService.IsAdmin)
                {
                    await Shell.Current.GoToAsync("//main");
                    return;
                }

                await LoadDataAsync();
            }
            catch (Exception ex)
            {
                _errorHandler.HandleError(ex);
            }
        }

        private async Task LoadDataAsync()
        {
            var users = await _userRepository.ListAsync();
            Users = users;
            TotalUsers = users.Count;
            AdminCount = users.Count(u => u.IsAdmin);
            GeneralUserCount = users.Count(u => !u.IsAdmin);

            var recipes = await _recipeRepository.ListAsync();
            Recipes = recipes;
            TotalRecipes = recipes.Count;
        }

        [RelayCommand]
        private async Task ToggleUserRole(UserAccount user)
        {
            if (!_authService.IsAdmin)
                return;

            if (user.ID == _authService.CurrentUser?.ID)
            {
                await Shell.Current.DisplayAlert("Action Blocked", "You cannot demote your own currently signed-in admin account.", "OK");
                return;
            }

            if (user.IsAdmin && await _userRepository.CountAdminsAsync() <= 1)
            {
                await Shell.Current.DisplayAlert("Action Blocked", "At least one Admin account is required.", "OK");
                return;
            }

            user.Role = user.IsAdmin ? UserRole.GeneralUser : UserRole.Admin;
            await _userRepository.SaveAsync(user);
            await LoadDataAsync();
            await AppShell.DisplayToastAsync($"{user.DisplayName} is now {user.RoleDisplay}");
        }

        [RelayCommand]
        private async Task DeleteUser(UserAccount user)
        {
            if (!_authService.IsAdmin)
                return;

            if (user.ID == _authService.CurrentUser?.ID)
            {
                await Shell.Current.DisplayAlert("Action Blocked", "To delete your own account, go to Profile -> Delete Account.", "OK");
                return;
            }

            bool confirmed = await Shell.Current.DisplayAlert(
                "Delete User",
                $"Delete account @{user.Username} ({user.DisplayName})?",
                "Delete",
                "Cancel");

            if (!confirmed)
                return;

            await _dailyLogRepository.DeleteByUserAsync(user.ID);
            await _userRepository.DeleteAsync(user.ID);
            await LoadDataAsync();
            await AppShell.DisplayToastAsync($"Deleted @{user.Username}");
        }

        [RelayCommand]
        private Task EditRecipe(Recipe recipe) =>
            Shell.Current.GoToAsync($"recipe?id={recipe.ID}");

        [RelayCommand]
        private async Task DeleteRecipe(Recipe recipe)
        {
            if (!_authService.IsAdmin)
                return;

            bool confirmed = await Shell.Current.DisplayAlert(
                "Delete Recipe",
                $"Delete recipe \"{recipe.Name}\"?",
                "Delete",
                "Cancel");

            if (!confirmed)
                return;

            await _recipeRepository.DeleteItemAsync(recipe);
            await LoadDataAsync();
            await AppShell.DisplayToastAsync("Recipe removed");
        }
    }
}
