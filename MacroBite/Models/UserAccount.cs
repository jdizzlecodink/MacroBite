using System.Text.Json.Serialization;

namespace MacroBite.Models
{
    public class UserAccount
    {
        public int ID { get; set; }
        public string Username { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;
        public string PasswordSalt { get; set; } = string.Empty;
        public UserRole Role { get; set; } = UserRole.GeneralUser;

        public string DisplayName { get; set; } = string.Empty;
        public string Bio { get; set; } = string.Empty;
        public string ProfileImagePath { get; set; } = string.Empty;
        public string FitnessGoal { get; set; } = "Build Muscle";
        public string DietaryPreference { get; set; } = "High Protein";

        public int TargetCalories { get; set; } = 2000;
        public int TargetProtein { get; set; } = 150;
        public int TargetCarbs { get; set; } = 200;
        public int TargetFat { get; set; } = 65;

        public string CreatedAt { get; set; } = DateTime.UtcNow.ToString("yyyy-MM-dd");

        [JsonIgnore]
        public bool IsAdmin => Role == UserRole.Admin;

        [JsonIgnore]
        public string RoleDisplay => IsAdmin ? "Admin" : "General User";

        [JsonIgnore]
        public string HandleDisplay => string.IsNullOrWhiteSpace(Username) ? "" : $"@{Username}";

        [JsonIgnore]
        public bool HasProfileImage => !string.IsNullOrWhiteSpace(ProfileImagePath) && File.Exists(ProfileImagePath);

        [JsonIgnore]
        public bool HasNoProfileImage => !HasProfileImage;

        [JsonIgnore]
        public string Initials
        {
            get
            {
                var source = string.IsNullOrWhiteSpace(DisplayName) ? Username : DisplayName;
                if (string.IsNullOrWhiteSpace(source))
                    return "MB";

                var parts = source.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length >= 2)
                    return $"{char.ToUpperInvariant(parts[0][0])}{char.ToUpperInvariant(parts[1][0])}";

                return source.Length >= 2
                    ? source[..2].ToUpperInvariant()
                    : source[..1].ToUpperInvariant();
            }
        }

        [JsonIgnore]
        public string MemberSinceDisplay =>
            DateTime.TryParse(CreatedAt, out var dt)
                ? $"Member since {dt:MMM yyyy}"
                : "MacroBite Member";
    }
}
