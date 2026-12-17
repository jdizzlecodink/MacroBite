namespace MacroBite.Data
{
    public static class Constants
    {
        public const string DatabaseFilename = "MacroBite.db3";
        public const string SeededPreferenceKey = "macrobite_is_seeded_v2";

        public static string DatabasePath =>
            $"Data Source={Path.Combine(FileSystem.AppDataDirectory, DatabaseFilename)}";
    }
}
