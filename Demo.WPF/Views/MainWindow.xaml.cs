using System.Windows;
using Demo.WPF.ViewModels;

namespace Demo.WPF.Views
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
        }
        
        // This method is used from App.xaml.cs
        public void SetViewModel(MainViewModel viewModel)
        {
            DataContext = viewModel;
        }
    }
}