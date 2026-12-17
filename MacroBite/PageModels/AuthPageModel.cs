using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MacroBite.Models;
using MacroBite.Services;

namespace MacroBite.PageModels
{
    public partial class AuthPageModel : ObservableObject
    {
        private readonly AuthService _authService;
        private readonly IServiceProvider _serviceProvider;

        [ObservableProperty]
        private bool _isSignUpMode;

        [ObservableProperty]
        private string _loginIdentifier = string.Empty;

        [ObservableProperty]
        private string _loginPassword = string.Empty;

        [ObservableProperty]
        private string _displayName = string.Empty;

        [ObservableProperty]
        private string _username = string.Empty;

        [ObservableProperty]
        private string _email = string.Empty;

        [ObservableProperty]
        private string _registerPassword = string.Empty;

        [ObservableProperty]
        private string _confirmPassword = string.Empty;

        [ObservableProperty]
        private bool _isAdminRoleSelected;

        [ObservableProperty]
        private string _errorMessage = string.Empty;

        [ObservableProperty]
        private bool _hasError;

        [ObservableProperty]
        private bool _isBusy;

        public bool IsSignInMode => !IsSignUpMode;
        public bool IsGeneralUserRoleSelected => !IsAdminRoleSelected;

        public string SelectedRoleDescription => IsAdminRoleSelected
            ? "Admin: Full access to manage all recipes, global meal categories & dietary tags, and user roles."
            : "General User: Create & manage your own recipes, track personal daily macros, favorite & share recipes.";

        public AuthPageModel(AuthService authService, IServiceProvider serviceProvider)
        {
            _authService = authService;
            _serviceProvider = serviceProvider;
        }

        partial void OnIsSignUpModeChanged(bool value)
        {
            OnPropertyChanged(nameof(IsSignInMode));
            ClearError();
        }

        partial void OnIsAdminRoleSelectedChanged(bool value)
        {
            OnPropertyChanged(nameof(IsGeneralUserRoleSelected));
            OnPropertyChanged(nameof(SelectedRoleDescription));
        }

        private void ClearError()
        {
            ErrorMessage = string.Empty;
            HasError = false;
        }

        private void ShowError(string message)
        {
            ErrorMessage = message;
            HasError = !string.IsNullOrWhiteSpace(message);
        }

        [RelayCommand]
        private void SwitchToSignIn() => IsSignUpMode = false;

        [RelayCommand]
        private void SwitchToSignUp() => IsSignUpMode = true;

        [RelayCommand]
        private void SelectGeneralUserRole() => IsAdminRoleSelected = false;

        [RelayCommand]
        private void SelectAdminRole() => IsAdminRoleSelected = true;

        [RelayCommand]
        private async Task SignIn()
        {
            if (IsBusy)
                return;

            ClearError();
            IsBusy = true;
            try
            {
                var (success, error) = await _authService.LoginAsync(LoginIdentifier, LoginPassword);
                if (!success)
                {
                    ShowError(error);
                    return;
                }

                NavigateIntoApp();
            }
            finally
            {
                IsBusy = false;
            }
        }

        [RelayCommand]
        private async Task CreateAccount()
        {
            if (IsBusy)
                return;

            ClearError();

            if (RegisterPassword != ConfirmPassword)
            {
                ShowError("Passwords do not match.");
                return;
            }

            IsBusy = true;
            try
            {
                var role = IsAdminRoleSelected ? UserRole.Admin : UserRole.GeneralUser;
                var (success, error) = await _authService.RegisterAsync(
                    DisplayName,
                    Username,
                    Email,
                    RegisterPassword,
                    role);

                if (!success)
                {
                    ShowError(error);
                    return;
                }

                NavigateIntoApp();
            }
            finally
            {
                IsBusy = false;
            }
        }

        private void NavigateIntoApp()
        {
            if (Application.Current?.Windows.FirstOrDefault() is Window window)
            {
                window.Page = _serviceProvider.GetRequiredService<AppShell>();
            }
        }
    }
}
