using CommunityToolkit.Maui;
using Microsoft.Extensions.Logging;
using Syncfusion.Maui.Toolkit.Hosting;

namespace MacroBite
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .UseMauiCommunityToolkit()
                .ConfigureSyncfusionToolkit()
                .ConfigureMauiHandlers(handlers =>
                {
#if IOS || MACCATALYST
                    handlers.AddHandler<Microsoft.Maui.Controls.CollectionView, Microsoft.Maui.Controls.Handlers.Items2.CollectionViewHandler2>();
#endif
                })
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                    fonts.AddFont("SegoeUI-Semibold.ttf", "SegoeSemibold");
                    fonts.AddFont("FluentSystemIcons-Regular.ttf", FluentUI.FontFamily);
                });

#if DEBUG
            builder.Logging.AddDebug();
            builder.Services.AddLogging(configure => configure.AddDebug());
#endif

            // Data & Services
            builder.Services.AddSingleton<UserRepository>();
            builder.Services.AddSingleton<RecipeRepository>();
            builder.Services.AddSingleton<RecipeItemRepository>();
            builder.Services.AddSingleton<CategoryRepository>();
            builder.Services.AddSingleton<TagRepository>();
            builder.Services.AddSingleton<DailyLogRepository>();
            builder.Services.AddSingleton<FollowRepository>();
            builder.Services.AddSingleton<RatingRepository>();
            builder.Services.AddSingleton<ShoppingListRepository>();
            builder.Services.AddSingleton<AuthService>();
            builder.Services.AddSingleton<ModalErrorHandler>();

            // Shell & Auth
            builder.Services.AddTransient<AppShell>();
            builder.Services.AddTransient<AuthPageModel>();
            builder.Services.AddTransient<AuthPage>();

            // PageModels & Pages
            builder.Services.AddSingleton<MainPageModel>();
            builder.Services.AddSingleton<MyRecipesPageModel>();
            builder.Services.AddSingleton<RecipeListPageModel>();
            builder.Services.AddSingleton<ShoppingListPageModel>();
            builder.Services.AddSingleton<ManageMetaPageModel>();
            builder.Services.AddTransient<MyRecipesPage>();
            builder.Services.AddTransient<ShoppingListPage>();
            builder.Services.AddTransient<ProfilePageModel>();
            builder.Services.AddTransient<ProfilePage>();
            builder.Services.AddTransient<AdminPageModel>();
            builder.Services.AddTransient<AdminPage>();

            builder.Services.AddTransientWithShellRoute<RecipeDetailPage, RecipeDetailPageModel>("recipe");

            return builder.Build();
        }
    }
}
