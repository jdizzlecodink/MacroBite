namespace MacroBite.Models
{
    public class MacroChartData
    {
        public string Macro { get; set; } = string.Empty;
        public int Grams { get; set; }
        public int Calories { get; set; }

        public MacroChartData(string macro, int grams, int calories)
        {
            Macro = macro;
            Grams = grams;
            Calories = calories;
        }
    }
}
