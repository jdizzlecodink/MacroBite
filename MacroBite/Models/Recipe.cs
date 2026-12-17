using System.Text.Json.Serialization;

namespace MacroBite.Models
{
    public class Recipe
    {
        public int ID { get; set; }
        public int OwnerUserID { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Icon { get; set; } = string.Empty;
        public string ImagePath { get; set; } = string.Empty;
        public string Author { get; set; } = "MacroBite Kitchen";

        public int PrepTimeMinutes { get; set; } = 10;
        public int CookTimeMinutes { get; set; } = 15;
        public int Servings { get; set; } = 2;

        public int Calories { get; set; }
        public int Protein { get; set; }
        public int Carbs { get; set; }
        public int Fat { get; set; }

        [JsonIgnore]
        public bool IsFavorite { get; set; }

        [JsonIgnore]
        public int LikeCount { get; set; }

        [JsonIgnore]
        public double AverageRating { get; set; }

        [JsonIgnore]
        public int RatingCount { get; set; }

        [JsonIgnore]
        public int CategoryID { get; set; }

        public Category? Category { get; set; }

        public List<RecipeItem> Items { get; set; } = [];

        public List<Tag> Tags { get; set; } = [];

        [JsonIgnore]
        public bool HasImage => !string.IsNullOrWhiteSpace(ImagePath) && File.Exists(ImagePath);

        [JsonIgnore]
        public bool HasNoImage => !HasImage;

        [JsonIgnore]
        public bool HasRatings => RatingCount > 0;

        [JsonIgnore]
        public string RatingDisplay => RatingCount > 0
            ? $"★ {AverageRating:0.0} ({RatingCount})"
            : "No ratings";

        [JsonIgnore]
        public int TotalTimeMinutes => PrepTimeMinutes + CookTimeMinutes;

        [JsonIgnore]
        public string TotalTimeDisplay => $"{TotalTimeMinutes} min";

        [JsonIgnore]
        public string ServingsDisplay => Servings == 1 ? "1 serving" : $"{Servings} servings";

        [JsonIgnore]
        public string CaloriesDisplay => $"{Calories} kcal";

        [JsonIgnore]
        public string ProteinDisplay => $"P {Protein}g";

        [JsonIgnore]
        public string CarbsDisplay => $"C {Carbs}g";

        [JsonIgnore]
        public string FatDisplay => $"F {Fat}g";

        [JsonIgnore]
        public string MacroSummary => $"{Calories} kcal  •  {Protein}g P  •  {Carbs}g C  •  {Fat}g F";

        [JsonIgnore]
        public string AuthorDisplay => string.IsNullOrWhiteSpace(Author) ? "by MacroBite Kitchen" : $"by {Author}";

        [JsonIgnore]
        public string CategoryTitle => Category?.Title ?? "Uncategorized";

        [JsonIgnore]
        public Brush CategoryColorBrush => Category?.ColorBrush ?? new SolidColorBrush(Color.FromArgb("#1B7A43"));

        public override string ToString() => $"{Name}";
    }
}
