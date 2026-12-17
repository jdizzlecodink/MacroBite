using CommunityToolkit.Mvvm.Input;
using MacroBite.Models;

namespace MacroBite.PageModels
{
    public interface IRecipeItemPageModel
    {
        IAsyncRelayCommand<RecipeItem> NavigateToItemCommand { get; }
        bool IsBusy { get; }
    }
}
