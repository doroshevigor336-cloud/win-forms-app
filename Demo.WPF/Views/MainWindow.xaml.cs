using System.Windows;
using Demo.WPF.ViewModels;
using Demo.WPF.Services;
using System.Windows.Controls;

namespace Demo.WPF.Views
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            App.LanguageChanged += (s, e) => UpdateUILanguage();
        }
        
        public void SetViewModel(MainViewModel viewModel)
        {
            DataContext = viewModel;
        }

        private void SetRussianLanguage(object sender, RoutedEventArgs e)
        {
            App.ChangeLanguage("ru-RU");
        }

        private void SetEnglishLanguage(object sender, RoutedEventArgs e)
        {
            App.ChangeLanguage("en-US");
        }

        private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            var viewModel = DataContext as MainViewModel;
            if (viewModel != null)
            {
                await viewModel.InitializeAsync();
            }
        }

        // Updates UI based on language
        private void UpdateUILanguage()
        {
            this.Title = ResourceService.MainWindow_Title;
            
            RussianLanguageButton.Content = ResourceService.Language_Russian;
            EnglishLanguageButton.Content = ResourceService.Language_English;
            
            ImportButton.Content = ResourceService.Import_Button;
            CancelButton.Content = ResourceService.Cancel_Button;
            ExportExcelButton.Content = ResourceService.ExportExcel_Button;
            ExportXmlButton.Content = ResourceService.ExportXml_Button;
            
            LastNameLabel.Content = ResourceService.Filter_LastName;
            FirstNameLabel.Content = ResourceService.Filter_FirstName;
            SurNameLabel.Content = ResourceService.Filter_SurName;
            CityLabel.Content = ResourceService.Filter_City;
            CountryLabel.Content = ResourceService.Filter_Country;
            DateFromLabel.Content = ResourceService.Filter_DateFrom;
            DateToLabel.Content = ResourceService.Filter_DateTo;
            
            PrevPageButton.Content = ResourceService.Pagination_Prev;
            NextPageButton.Content = ResourceService.Pagination_Next;
        }

        private void PageNumberBox_LostFocus(object sender, RoutedEventArgs e)
        {
        var textBox = sender as TextBox;
        if (textBox != null && int.TryParse(textBox.Text, out int page))
            {
            var viewModel = DataContext as MainViewModel;
            if (viewModel != null && page != viewModel.CurrentPage)
                {
                viewModel.CurrentPage = page;
                viewModel.LoadData();
                }
            }
        }
    }
}