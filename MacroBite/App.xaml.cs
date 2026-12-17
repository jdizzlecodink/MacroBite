using MacroBite.Services;

namespace MacroBite
{
    public partial class App : Application
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly AuthService _authService;

        public App(IServiceProvider serviceProvider, AuthService authService)
        {
            InitializeComponent();
            _serviceProvider = serviceProvider;
            _authService = authService;
            UserAppTheme = AppTheme.Dark;
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            bool restored = false;
            try
            {
                restored = Task.Run(() => _authService.TryRestoreSessionAsync()).GetAwaiter().GetResult();
            }
            catch
            {
                restored = false;
            }

            Page rootPage = restored
                ? _serviceProvider.GetRequiredService<AppShell>()
                : _serviceProvider.GetRequiredService<AuthPage>();

            return new Window(rootPage);
        }
    }
}
