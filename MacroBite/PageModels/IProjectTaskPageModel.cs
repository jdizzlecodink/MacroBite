using CommunityToolkit.Mvvm.Input;
using MacroBite.Models;

namespace MacroBite.PageModels
{
    public interface IProjectTaskPageModel
    {
        IAsyncRelayCommand<ProjectTask> NavigateToTaskCommand { get; }
        bool IsBusy { get; }
    }
}