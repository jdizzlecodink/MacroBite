using CommunityToolkit.Maui.Alerts;
using CommunityToolkit.Maui.Core;
using MacroBite.Services;
using Font = Microsoft.Maui.Font;

namespace MacroBite
{
    public partial class AppShell : Shell
    {
        private readonly AuthService _authService;

        public AppShell(AuthService authService)
        {
            InitializeComponent();
            _authService = authService;
            _authService.CurrentUserChanged += OnCurrentUserChanged;
            RefreshUserHeaderAndRole();
        }

        private void OnCurrentUserChanged(object? sender, EventArgs e)
        {
            MainThread.BeginInvokeOnMainThread(RefreshUserHeaderAndRole);
        }

        private void RefreshUserHeaderAndRole()
        {
            var user = _authService.CurrentUser;
            AdminShellContent.FlyoutItemIsVisible = _authService.IsAdmin;

            if (user is null)
            {
                HeaderNameLabel.Text = "MacroBite";
                HeaderRoleLabel.Text = "Guest";
                HeaderInitialsLabel.Text = "MB";
                HeaderInitialsLabel.IsVisible = true;
                HeaderAvatarImage.IsVisible = false;
                return;
            }

            HeaderNameLabel.Text = user.DisplayName;
            HeaderRoleLabel.Text = user.RoleDisplay;
            HeaderInitialsLabel.Text = user.Initials;

            if (user.HasProfileImage)
            {
                HeaderAvatarImage.Source = ImageSource.FromFile(user.ProfileImagePath);
                HeaderAvatarImage.IsVisible = true;
                HeaderInitialsLabel.IsVisible = false;
            }
            else
            {
                HeaderAvatarImage.IsVisible = false;
                HeaderInitialsLabel.IsVisible = true;
            }
        }

        private async void OnFlyoutHeaderTapped(object? sender, TappedEventArgs e)
        {
            FlyoutIsPresented = false;
            await GoToAsync("//profile");
        }

        public static async Task DisplaySnackbarAsync(string message)
        {
            CancellationTokenSource cancellationTokenSource = new CancellationTokenSource();

            var snackbarOptions = new SnackbarOptions
            {
                BackgroundColor = Color.FromArgb("#1B7A43"),
                TextColor = Colors.White,
                ActionButtonTextColor = Color.FromArgb("#D7EFE0"),
                CornerRadius = new CornerRadius(12),
                Font = Font.SystemFontOfSize(15),
                ActionButtonFont = Font.SystemFontOfSize(14)
            };

            var snackbar = Snackbar.Make(message, visualOptions: snackbarOptions);

            await snackbar.Show(cancellationTokenSource.Token);
        }

        public static async Task DisplayToastAsync(string message)
        {
            // Toast is currently not working in MCT on Windows
            if (OperatingSystem.IsWindows())
                return;

            var toast = Toast.Make(message, textSize: 18);

            var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            await toast.Show(cts.Token);
        }
    }
}
