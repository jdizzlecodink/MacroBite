using CommunityToolkit.Mvvm.ComponentModel;

namespace MacroBite.Models
{
    public partial class ChefSummary : ObservableObject
    {
        public required UserAccount User { get; set; }
        public int RecipeCount { get; set; }

        [ObservableProperty]
        private int _followerCount;

        [ObservableProperty]
        private bool _isFollowing;

        partial void OnIsFollowingChanged(bool value)
        {
            OnPropertyChanged(nameof(FollowButtonText));
            OnPropertyChanged(nameof(StatsDisplay));
        }

        partial void OnFollowerCountChanged(int value)
        {
            OnPropertyChanged(nameof(StatsDisplay));
        }

        public string FollowButtonText => IsFollowing ? "Following" : "Follow";

        public string StatsDisplay =>
            $"{RecipeCount} {(RecipeCount == 1 ? "recipe" : "recipes")}  •  {FollowerCount} {(FollowerCount == 1 ? "follower" : "followers")}";
    }
}
