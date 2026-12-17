namespace MacroBite.Data
{
    public static class Constants
    {
        public const string DatabaseFilename = "MacroBiteApp.db3";

        public const string CurrentUserIdKey = "macrobite_current_user_id";

        public static string DatabasePath =>
            $"Data Source={Path.Combine(FileSystem.AppDataDirectory, DatabaseFilename)}";
    }
}
