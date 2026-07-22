using MacroBite.Models;
using MacroBite.PageModels;

namespace MacroBite.Pages
{
    public partial class MainPage : ContentPage
    {
        public MainPage(MainPageModel model)
        {
            InitializeComponent();
            BindingContext = model;
        }
    }
}