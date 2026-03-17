using System.Windows;
using CsvWpfApp.ViewModels;

namespace CsvWpfApp.Views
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