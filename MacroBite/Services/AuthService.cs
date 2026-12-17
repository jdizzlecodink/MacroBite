using System.Security.Cryptography;
using System.Text;
using MacroBite.Data;
using MacroBite.Models;

namespace MacroBite.Services
{
    public class AuthService
    {
        private readonly UserRepository _userRepository;
        private readonly DailyLogRepository _dailyLogRepository;
        private readonly FollowRepository _followRepository;
        private readonly ShoppingListRepository _shoppingListRepository;

        public UserAccount? CurrentUser { get; private set; }
        public bool IsAuthenticated => CurrentUser is not null;
        public bool IsAdmin => CurrentUser?.Role == UserRole.Admin;

        public event EventHandler? CurrentUserChanged;

        public AuthService(
            UserRepository userRepository,
            DailyLogRepository dailyLogRepository,
            FollowRepository followRepository,
            ShoppingListRepository shoppingListRepository)
        {
            _userRepository = userRepository;
            _dailyLogRepository = dailyLogRepository;
            _followRepository = followRepository;
            _shoppingListRepository = shoppingListRepository;
        }

        public async Task<bool> TryRestoreSessionAsync()
        {
            int userId = Preferences.Default.Get(Constants.CurrentUserIdKey, 0);
            if (userId <= 0)
                return false;

            var user = await _userRepository.GetByIdAsync(userId);
            if (user is null)
            {
                Preferences.Default.Remove(Constants.CurrentUserIdKey);
                return false;
            }

            CurrentUser = user;
            CurrentUserChanged?.Invoke(this, EventArgs.Empty);
            return true;
        }

        public async Task<(bool Success, string Error)> RegisterAsync(
            string displayName,
            string username,
            string email,
            string password,
            UserRole role)
        {
            displayName = displayName.Trim();
            username = username.Trim();
            email = email.Trim();

            if (string.IsNullOrWhiteSpace(displayName))
                return (false, "Please enter your name.");

            if (string.IsNullOrWhiteSpace(username) || username.Length < 3)
                return (false, "Username must be at least 3 characters.");

            if (string.IsNullOrWhiteSpace(email) || !email.Contains('@'))
                return (false, "Please enter a valid email address.");

            if (string.IsNullOrWhiteSpace(password) || password.Length < 6)
                return (false, "Password must be at least 6 characters.");

            var existingByUsername = await _userRepository.GetByUsernameOrEmailAsync(username);
            if (existingByUsername is not null)
                return (false, "That username is already taken.");

            var existingByEmail = await _userRepository.GetByUsernameOrEmailAsync(email);
            if (existingByEmail is not null)
                return (false, "An account with that email already exists.");

            var salt = GenerateSalt();
            var hash = HashPassword(password, salt);

            var user = new UserAccount
            {
                DisplayName = displayName,
                Username = username,
                Email = email,
                PasswordSalt = salt,
                PasswordHash = hash,
                Role = role,
                CreatedAt = DateTime.UtcNow.ToString("yyyy-MM-dd")
            };

            await _userRepository.SaveAsync(user);
            SetActiveUser(user);
            return (true, string.Empty);
        }

        public async Task<(bool Success, string Error)> LoginAsync(string usernameOrEmail, string password)
        {
            if (string.IsNullOrWhiteSpace(usernameOrEmail) || string.IsNullOrWhiteSpace(password))
                return (false, "Please enter your username/email and password.");

            var user = await _userRepository.GetByUsernameOrEmailAsync(usernameOrEmail.Trim());
            if (user is null)
                return (false, "Invalid credentials. Check your username/email and password.");

            var computed = HashPassword(password, user.PasswordSalt);
            if (!CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(computed),
                Encoding.UTF8.GetBytes(user.PasswordHash)))
            {
                return (false, "Invalid credentials. Check your username/email and password.");
            }

            SetActiveUser(user);
            return (true, string.Empty);
        }

        public async Task<(bool Success, string Error)> UpdateProfileAsync(UserAccount updated)
        {
            if (CurrentUser is null)
                return (false, "No active session.");

            if (string.IsNullOrWhiteSpace(updated.DisplayName))
                return (false, "Display name is required.");

            if (string.IsNullOrWhiteSpace(updated.Email) || !updated.Email.Contains('@'))
                return (false, "A valid email address is required.");

            var existingEmail = await _userRepository.GetByUsernameOrEmailAsync(updated.Email);
            if (existingEmail is not null && existingEmail.ID != updated.ID)
                return (false, "Another account already uses that email.");

            await _userRepository.SaveAsync(updated);
            CurrentUser = updated;
            CurrentUserChanged?.Invoke(this, EventArgs.Empty);
            return (true, string.Empty);
        }

        public async Task UpdateDailyGoalsAsync(int calories, int protein, int carbs, int fat)
        {
            if (CurrentUser is null)
                return;

            CurrentUser.TargetCalories = Math.Max(500, calories);
            CurrentUser.TargetProtein = Math.Max(10, protein);
            CurrentUser.TargetCarbs = Math.Max(0, carbs);
            CurrentUser.TargetFat = Math.Max(10, fat);

            await _userRepository.SaveAsync(CurrentUser);
            CurrentUserChanged?.Invoke(this, EventArgs.Empty);
        }

        public async Task<(bool Success, string Error)> ChangePasswordAsync(string currentPassword, string newPassword)
        {
            if (CurrentUser is null)
                return (false, "No active session.");

            if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 6)
                return (false, "New password must be at least 6 characters.");

            var currentHash = HashPassword(currentPassword, CurrentUser.PasswordSalt);
            if (!CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(currentHash),
                Encoding.UTF8.GetBytes(CurrentUser.PasswordHash)))
            {
                return (false, "Current password is incorrect.");
            }

            CurrentUser.PasswordSalt = GenerateSalt();
            CurrentUser.PasswordHash = HashPassword(newPassword, CurrentUser.PasswordSalt);
            await _userRepository.SaveAsync(CurrentUser);
            return (true, string.Empty);
        }

        public async Task<(bool Success, string Error)> DeleteCurrentAccountAsync()
        {
            if (CurrentUser is null)
                return (false, "No active session.");

            var userId = CurrentUser.ID;
            await _dailyLogRepository.DeleteByUserAsync(userId);
            await _followRepository.DeleteByUserAsync(userId);
            await _shoppingListRepository.ClearAllForUserAsync(userId);
            await _userRepository.DeleteAsync(userId);
            Logout();
            return (true, string.Empty);
        }

        public void Logout()
        {
            CurrentUser = null;
            Preferences.Default.Remove(Constants.CurrentUserIdKey);
            CurrentUserChanged?.Invoke(this, EventArgs.Empty);
        }

        public bool CanEditRecipe(Recipe? recipe)
        {
            if (CurrentUser is null)
                return false;

            if (IsAdmin)
                return true;

            if (recipe is null || recipe.ID == 0)
                return true;

            return recipe.OwnerUserID == CurrentUser.ID;
        }

        private void SetActiveUser(UserAccount user)
        {
            CurrentUser = user;
            Preferences.Default.Set(Constants.CurrentUserIdKey, user.ID);
            CurrentUserChanged?.Invoke(this, EventArgs.Empty);
        }

        private static string GenerateSalt()
        {
            byte[] bytes = RandomNumberGenerator.GetBytes(16);
            return Convert.ToBase64String(bytes);
        }

        private static string HashPassword(string password, string salt)
        {
            var combined = Encoding.UTF8.GetBytes($"{salt}:{password}");
            var hash = SHA256.HashData(combined);
            return Convert.ToBase64String(hash);
        }
    }
}
