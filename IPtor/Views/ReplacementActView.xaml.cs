using IPtor.ViewModels;
using System.Windows;

namespace IPtor.Views
{
    public partial class ReplacementActView : Window
    {
        public ReplacementActView(ReplacementActViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;
            viewModel.CloseAction = Close;
        }
    }
    public class InventoryNumberItem : ViewModelBase
    {
        private string _value;
        public string Value
        {
            get => _value;
            set => Set(ref _value, value);
        }
    }
}