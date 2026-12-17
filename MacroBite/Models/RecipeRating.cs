namespace MacroBite.Models
{
    public class RecipeRating
    {
        public int ID { get; set; }
        public int RecipeID { get; set; }
        public int UserID { get; set; }
        public string UserDisplayName { get; set; } = string.Empty;
        public int Stars { get; set; } = 5;
        public string Comment { get; set; } = string.Empty;
        public string CreatedAt { get; set; } = DateTime.UtcNow.ToString("yyyy-MM-dd");

        public string StarsDisplay => new string('★', Math.Clamp(Stars, 1, 5)) + new string('☆', 5 - Math.Clamp(Stars, 1, 5));
        public bool HasComment => !string.IsNullOrWhiteSpace(Comment);
        public string DateDisplay => DateTime.TryParse(CreatedAt, out var dt) ? dt.ToString("MMM d, yyyy") : CreatedAt;
    }
}
