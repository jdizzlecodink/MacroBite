using System.Text.Json.Serialization;

namespace MacroBite.Models
{
    public class RecipeItem
    {
        public int ID { get; set; }
        public string Title { get; set; } = string.Empty;
        public bool IsCompleted { get; set; }
        public bool IsStep { get; set; }

        [JsonIgnore]
        public int RecipeID { get; set; }

        [JsonIgnore]
        public int DisplayOrder { get; set; }

        [JsonIgnore]
        public string KindLabel => IsStep
            ? (DisplayOrder > 0 ? $"Step {DisplayOrder}" : "Step")
            : "Ingredient";
    }
}
