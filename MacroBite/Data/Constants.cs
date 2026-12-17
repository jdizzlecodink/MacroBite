namespace MacroBite.Data
{
    public static class Constants
    {
        public const string DatabaseFilename = "MacroBiteData.db3";

        public const string TargetCaloriesKey = "macrobite_target_calories";
        public const string TargetProteinKey = "macrobite_target_protein";
        public const string TargetCarbsKey = "macrobite_target_carbs";
        public const string TargetFatKey = "macrobite_target_fat";

        public static string DatabasePath =>
            $"Data Source={Path.Combine(FileSystem.AppDataDirectory, DatabaseFilename)}";
    }
}
