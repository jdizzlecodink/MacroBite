namespace MacroBite.Models
{
    public class DailyLogEntry
    {
        public int ID { get; set; }
        public int UserID { get; set; }
        public string DateKey { get; set; } = DateTime.Today.ToString("yyyy-MM-dd");
        public int RecipeID { get; set; }
        public string RecipeName { get; set; } = string.Empty;
        public int Calories { get; set; }
        public int Protein { get; set; }
        public int Carbs { get; set; }
        public int Fat { get; set; }
        public string LoggedTime { get; set; } = DateTime.Now.ToString("h:mm tt");

        public string MacroSummary => $"{Calories} kcal  •  P {Protein}g  •  C {Carbs}g  •  F {Fat}g";
    }
}
