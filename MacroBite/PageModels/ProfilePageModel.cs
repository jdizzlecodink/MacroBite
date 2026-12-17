using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MacroBite.Data;
using MacroBite.Models;
using MacroBite.Services;

namespace MacroBite.PageModels
{
    public partial class ProfilePageModel : ObservableObject
    {
        private readonly AuthService _authService;
        private readonly RecipeRepository _recipeRepository;
        private readonly DailyLogRepository _dailyLogRepository;
        private readonly FollowRepository _followRepository;
        private readonly ModalErrorHandler _errorHandler;
        private readonly IServiceProvider _serviceProvider;

        [ObservableProperty]
        private string _displayName = string.Empty;

        [ObservableProperty]
        private string _username = string.Empty;

        [ObservableProperty]
        private string _email = string.Empty;

        [ObservableProperty]
        private string _bio = string.Empty;

        [ObservableProperty]
        private string _profileImagePath = string.Empty;

        [ObservableProperty]
        private string _initials = "MB";

        [ObservableProperty]
        private string _roleDisplay = "General User";

        [ObservableProperty]
        private bool _isAdmin;

        [ObservableProperty]
        private string _memberSince = string.Empty;

        [ObservableProperty]
        private string _fitnessGoal = "Build Muscle";

        [ObservableProperty]
        private string _dietaryPreference = "High Protein";

        [ObservableProperty]
        private string _targetCaloriesText = "2000";

        [ObservableProperty]
        private string _targetProteinText = "150";

        [ObservableProperty]
        private string _targetCarbsText = "200";

        [ObservableProperty]
        private string _targetFatText = "65";

        [ObservableProperty]
        private int _recipesCreatedCount;

        [ObservableProperty]
        private int _followersCount;

        [ObservableProperty]
        private int _followingCount;

        [ObservableProperty]
        private int _favoritesCount;

        [ObservableProperty]
        private int _mealsLoggedTodayCount;

        // Password change fields
        [ObservableProperty]
        private string _currentPassword = string.Empty;

        [ObservableProperty]
        private string _newPassword = string.Empty;

        [ObservableProperty]
        private string _confirmNewPassword = string.Empty;

        [ObservableProperty]
        private List<string> _fitnessGoals =
        [
            "Build Muscle",
            "Fat Loss",
            "Maintenance",
            "Athletic Performance",
            "General Health"
        ];

        [ObservableProperty]
        private List<string> _dietaryPreferences =
        [
            "High Protein",
            "Balanced",
            "Low Carb",
            "Keto",
            "Vegetarian",
            "Vegan",
            "Gluten-Free"
        ];

        public bool HasProfileImage => !string.IsNullOrWhiteSpace(ProfileImagePath) && File.Exists(ProfileImagePath);
        public bool HasNoProfileImage => !HasProfileImage;
        public string HandleDisplay => string.IsNullOrWhiteSpace(Username) ? "" : $"@{Username}";

        public ProfilePageModel(
            AuthService authService,
            RecipeRepository recipeRepository,
            DailyLogRepository dailyLogRepository,
            FollowRepository followRepository,
            ModalErrorHandler errorHandler,
            IServiceProvider serviceProvider)
        {
            _authService = authService;
            _recipeRepository = recipeRepository;
            _dailyLogRepository = dailyLogRepository;
            _followRepository = followRepository;
            _errorHandler = errorHandler;
            _serviceProvider = serviceProvider;
        }

        partial void OnProfileImagePathChanged(string value)
        {
            OnPropertyChanged(nameof(HasProfileImage));
            OnPropertyChanged(nameof(HasNoProfileImage));
        }

        partial void OnUsernameChanged(string value) =>
            OnPropertyChanged(nameof(HandleDisplay));

        [RelayCommand]
        private async Task Appearing()
        {
            try
            {
                var user = _authService.CurrentUser;
                if (user is null)
                    return;

                DisplayName = user.DisplayName;
                Username = user.Username;
                Email = user.Email;
                Bio = user.Bio;
                ProfileImagePath = user.ProfileImagePath;
                Initials = user.Initials;
                RoleDisplay = user.RoleDisplay;
                IsAdmin = user.IsAdmin;
                MemberSince = user.MemberSinceDisplay;
                FitnessGoal = string.IsNullOrWhiteSpace(user.FitnessGoal) ? "Build Muscle" : user.FitnessGoal;
                DietaryPreference = string.IsNullOrWhiteSpace(user.DietaryPreference) ? "High Protein" : user.DietaryPreference;

                TargetCaloriesText = user.TargetCalories.ToString();
                TargetProteinText = user.TargetProtein.ToString();
                TargetCarbsText = user.TargetCarbs.ToString();
                TargetFatText = user.TargetFat.ToString();

                var allRecipes = await _recipeRepository.ListAsync(user.ID);
                RecipesCreatedCount = allRecipes.Count(r => r.OwnerUserID == user.ID);
                FavoritesCount = allRecipes.Count(r => r.IsFavorite);
                FollowersCount = await _followRepository.GetFollowerCountAsync(user.ID);
                FollowingCount = await _followRepository.GetFollowingCountAsync(user.ID);

                var todayLogs = await _dailyLogRepository.ListByDateAsync(user.ID, DateTime.Today.ToString("yyyy-MM-dd"));
                MealsLoggedTodayCount = todayLogs.Count;
            }
            catch (Exception ex)
            {
                _errorHandler.HandleError(ex);
            }
        }

        [RelayCommand]
        private async Task PickProfilePhoto()
        {
            try
            {
                var photo = await MediaPicker.Default.PickPhotoAsync(new MediaPickerOptions
                {
                    Title = "Choose a profile photo"
                });

                if (photo is null)
                    return;

                var avatarsDir = Path.Combine(FileSystem.AppDataDirectory, "avatars");
                Directory.CreateDirectory(avatarsDir);

                var ext = Path.GetExtension(photo.FileName);
                if (string.IsNullOrWhiteSpace(ext))
                    ext = ".jpg";

                var destFile = Path.Combine(avatarsDir, $"avatar_{_authService.CurrentUser?.ID ?? 0}_{DateTime.UtcNow.Ticks}{ext}");
                await using var sourceStream = await photo.OpenReadAsync();
                await using var destStream = File.OpenWrite(destFile);
                await sourceStream.CopyToAsync(destStream);

                ProfileImagePath = destFile;

                if (_authService.CurrentUser is not null)
                {
                    _authService.CurrentUser.ProfileImagePath = destFile;
                    await _authService.UpdateProfileAsync(_authService.CurrentUser);
                }

                await AppShell.DisplayToastAsync("Profile photo updated!");
            }
            catch (Exception ex)
            {
                _errorHandler.HandleError(ex);
            }
        }

        [RelayCommand]
        private async Task RemoveProfilePhoto()
        {
            ProfileImagePath = string.Empty;
            if (_authService.CurrentUser is not null)
            {
                _authService.CurrentUser.ProfileImagePath = string.Empty;
                await _authService.UpdateProfileAsync(_authService.CurrentUser);
            }
            await AppShell.DisplayToastAsync("Profile photo removed");
        }

        [RelayCommand]
        private async Task SaveProfile()
        {
            var user = _authService.CurrentUser;
            if (user is null)
                return;

            user.DisplayName = DisplayName.Trim();
            user.Email = Email.Trim();
            user.Bio = Bio.Trim();
            user.FitnessGoal = FitnessGoal;
            user.DietaryPreference = DietaryPreference;
            user.ProfileImagePath = ProfileImagePath;

            var (success, error) = await _authService.UpdateProfileAsync(user);
            if (!success)
            {
                await Shell.Current.DisplayAlert("Profile Error", error, "OK");
                return;
            }

            Initials = user.Initials;
            await AppShell.DisplayToastAsync("Profile saved!");
        }

        [RelayCommand]
        private async Task SaveMacroGoals()
        {
            int cals = int.TryParse(TargetCaloriesText, out var c) ? c : 2000;
            int pro = int.TryParse(TargetProteinText, out var p) ? p : 150;
            int carbs = int.TryParse(TargetCarbsText, out var cb) ? cb : 200;
            int fat = int.TryParse(TargetFatText, out var f) ? f : 65;

            await _authService.UpdateDailyGoalsAsync(cals, pro, carbs, fat);

            if (_authService.CurrentUser is not null)
            {
                TargetCaloriesText = _authService.CurrentUser.TargetCalories.ToString();
                TargetProteinText = _authService.CurrentUser.TargetProtein.ToString();
                TargetCarbsText = _authService.CurrentUser.TargetCarbs.ToString();
                TargetFatText = _authService.CurrentUser.TargetFat.ToString();
            }

            await AppShell.DisplayToastAsync("Daily macro goals saved!");
        }

        [RelayCommand]
        private async Task ChangePassword()
        {
            if (NewPassword != ConfirmNewPassword)
            {
                await Shell.Current.DisplayAlert("Password Mismatch", "New passwords do not match.", "OK");
                return;
            }

            var (success, error) = await _authService.ChangePasswordAsync(CurrentPassword, NewPassword);
            if (!success)
            {
                await Shell.Current.DisplayAlert("Password Error", error, "OK");
                return;
            }

            CurrentPassword = string.Empty;
            NewPassword = string.Empty;
            ConfirmNewPassword = string.Empty;
            await Shell.Current.DisplayAlert("Password Updated", "Your password has been changed successfully.", "OK");
        }

        [RelayCommand]
        private async Task SignOut()
        {
            bool confirmed = await Shell.Current.DisplayAlert("Sign Out", "Are you sure you want to sign out?", "Sign Out", "Cancel");
            if (!confirmed)
                return;

            _authService.Logout();
            ReturnToAuthScreen();
        }

        [RelayCommand]
        private async Task DeleteAccount()
        {
            bool confirmed = await Shell.Current.DisplayAlert(
                "Delete Account",
                "This will permanently delete your account and personal daily macro logs. Continue?",
                "Delete Account",
                "Cancel");

            if (!confirmed)
                return;

            await _authService.DeleteCurrentAccountAsync();
            ReturnToAuthScreen();
        }

        private void ReturnToAuthScreen()
        {
            if (Application.Current?.Windows.FirstOrDefault() is Window window)
            {
                window.Page = _serviceProvider.GetRequiredService<AuthPage>();
            }
        }
    }
}
