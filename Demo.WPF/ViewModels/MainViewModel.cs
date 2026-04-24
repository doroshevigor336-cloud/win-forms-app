using System;
using System.Collections.ObjectModel;
using System.Data;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Win32;
using Demo.WPF.Models;
using Demo.WPF.Services;

namespace Demo.WPF.ViewModels
{
    public class MainViewModel : ViewModelBase
    {
        private readonly AppDbContext _dbContext;
        private readonly FilterService _filterService;
        private readonly ExcelExportService _excelExportService;
        private readonly XmlExportService _xmlExportService;
        private readonly string _connectionString;
        private const int BATCH_SIZE = 5000;

        // Collections for data showcases
        private ObservableCollection<Record> _records = new();
        private ObservableCollection<string> _cities = new();
        private ObservableCollection<string> _countries = new();

        // Properties for filtration
        private string _selectedCity = ResourceService.Filter_AllCities;
        private string _selectedCountry = ResourceService.Filter_AllCountries;
        private string _firstName = string.Empty;
        private string _lastName = string.Empty;
        private string _surName = string.Empty;
        private DateTime _dateFrom;
        private DateTime _dateTo;

        // Status properties
        private string _statusMessage = string.Empty;
        private int _progressValue;
        private bool _isProgressVisible;

        // Property for buttons availability
        private bool _isImporting;
        private CancellationTokenSource? _cancellationTokenSource;

        // Pagination fields
        private int _currentPage = 1;
        private int _pageSize = 100;
        private int _totalPages;
        private int _totalRecords;
        private bool _isLoading = false;

        // Event for filters
        public event EventHandler? FiltersChanged;

        protected virtual void OnFiltersChanged()
        {
            FiltersChanged?.Invoke(this, EventArgs.Empty);
        }

        // Resets pages
        public void ResetToFirstPageAndReload()
        {
            _currentPage = 1;
            LoadFilters();
            LoadData();
        }

        public MainViewModel(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection") 
                ?? throw new InvalidOperationException("Connection string not found");
            _dbContext = new AppDbContext();
            _filterService = new FilterService(_dbContext);
            _excelExportService = new ExcelExportService(_filterService);
            _xmlExportService = new XmlExportService(_filterService);

            // Loads data when the filters are changed (event)
            FiltersChanged += (s, e) => LoadData();

            // Commands
            ImportCommand = new RelayCommand(ExecuteImport, CanExecuteImport);
            FilterCommand = new RelayCommand(ExecuteFilter);
            ExportExcelCommand = new RelayCommand(ExecuteExportExcel);
            ExportXmlCommand = new RelayCommand(ExecuteExportXml);
            CancelCommand = new RelayCommand(ExecuteCancel, CanExecuteCancel);
            
            // Pagination commands for optimization
            PrevPageCommand = new RelayCommand(ExecutePrevPage, CanExecutePrevPage);
            NextPageCommand = new RelayCommand(ExecuteNextPage, CanExecuteNextPage);

            GoToPageCommand = new RelayCommand(ExecuteGoToPage, CanExecuteGoToPage);

            // Standart values
            _dateFrom = DateTime.Today.AddMonths(-1);
            _dateTo = DateTime.Today;
        }

        public async Task InitializeAsync()
        {
            IsProgressVisible = true;
            StatusMessage = ResourceService.Status_LoadingFilters;
    
            await Task.Run(() => LoadFilters());
    
            StatusMessage = ResourceService.Status_LoadingData;
            await Task.Run(() => LoadData());
    
            IsProgressVisible = false;
            StatusMessage = $"{ResourceService.Status_RecordsLoaded} {Records.Count}";
        }

        // Collections for data showcases
        public ObservableCollection<Record> Records
        {
            get => _records;
            set => SetProperty(ref _records, value);
        }

        public ObservableCollection<string> Cities
        {
            get => _cities;
            set => SetProperty(ref _cities, value);
        }

        public ObservableCollection<string> Countries
        {
            get => _countries;
            set => SetProperty(ref _countries, value);
        }

        // Properties for filtration
        public string SelectedCity
        {
            get => _selectedCity;
            set
            {
                if (SetProperty(ref _selectedCity, value))
                {
                    _currentPage = 1;
                    OnFiltersChanged();
                }
            }
        }

        public string SelectedCountry
        {
            get => _selectedCountry;
            set
            {
                if (SetProperty(ref _selectedCountry, value))
                {
                    _currentPage = 1;
                    OnFiltersChanged();
                }
            }
        }

        public string FirstName
        {
            get => _firstName;
            set
            {
                if (SetProperty(ref _firstName, value))
                {
                    _currentPage = 1;
                    OnFiltersChanged();
                }
            }
        }

        public string LastName
        {
            get => _lastName;
            set
            {
                if (SetProperty(ref _lastName, value))
                {
                    _currentPage = 1;
                    OnFiltersChanged();
                }
            }
        }

        public string SurName
        {
            get => _surName;
            set
            {
                if (SetProperty(ref _surName, value))
                {
                    _currentPage = 1;
                    OnFiltersChanged();
                }
            }
        }

        public DateTime DateFrom
        {
            get => _dateFrom;
            set
            {
                if (SetProperty(ref _dateFrom, value))
                {
                    _currentPage = 1;
                    OnFiltersChanged();
                }
            }
        }

        public DateTime DateTo
        {
            get => _dateTo;
            set
            {
                if (SetProperty(ref _dateTo, value))
                {
                    _currentPage = 1;
                    OnFiltersChanged();
                }
            }
        }

        // Pagination properties
        public int CurrentPage
        {
            get => _currentPage;
            set => SetProperty(ref _currentPage, value);
        }

        public int TotalPages
        {
            get => _totalPages;
            set => SetProperty(ref _totalPages, value);
        }

        public string PageInfo => $"{ResourceService.Pagination_Page} {CurrentPage} {ResourceService.Pagination_Of} {TotalPages}";

        // Pagination commands
        public ICommand PrevPageCommand { get; }
        public ICommand NextPageCommand { get; }
        public ICommand GoToPageCommand { get; }

        private bool CanExecutePrevPage(object? parameter) => !_isLoading && CurrentPage > 1;
        private bool CanExecuteNextPage(object? parameter) => !_isLoading && CurrentPage < TotalPages;

        private void ExecutePrevPage(object? parameter)
        {
            if (CurrentPage > 1)
            {
                CurrentPage--;
                LoadData();
            }
        }

        private void ExecuteNextPage(object? parameter)
        {
            if (CurrentPage < TotalPages)
            {
                CurrentPage++;
                LoadData();
            }
        }

        private bool CanExecuteGoToPage(object? parameter)
        {
            if (_isLoading) return false;
            if (parameter is string text && int.TryParse(text, out int page))
            {
                return page >= 1 && page <= _totalPages && page != _currentPage;
            }
            return false;
        }

        private void ExecuteGoToPage(object? parameter)
        {
            if (parameter is string text && int.TryParse(text, out int page))
            {
                if (page >= 1 && page <= _totalPages && page != _currentPage)
                {
                    CurrentPage = page;
                    LoadData();
                }
            }
        }

        // Properties for status
        public string StatusMessage
        {
            get => _statusMessage;
            set => SetProperty(ref _statusMessage, value);
        }

        public int ProgressValue
        {
            get => _progressValue;
            set => SetProperty(ref _progressValue, value);
        }

        public bool IsProgressVisible
        {
            get => _isProgressVisible;
            set => SetProperty(ref _isProgressVisible, value);
        }

        // Properties for button unavailability
        public bool IsImporting
        {
            get => _isImporting;
            set
            {
                if (SetProperty(ref _isImporting, value))
                    CommandManager.InvalidateRequerySuggested();
            }
        }

        // Commands
        public ICommand ImportCommand { get; }
        public ICommand FilterCommand { get; }
        public ICommand ExportExcelCommand { get; }
        public ICommand ExportXmlCommand { get; }
        public ICommand CancelCommand { get; }

        private bool CanExecuteImport(object? parameter) => !IsImporting;
        private bool CanExecuteCancel(object? parameter) => IsImporting;

        private void ExecuteCancel(object? parameter)
        {
            _cancellationTokenSource?.Cancel();
        }

        // CSV import
        private async void ExecuteImport(object? parameter)
        {
            var dialog = new OpenFileDialog
            {
                Filter = "CSV files (*.csv)|*.csv|All files (*.*)|*.*",
                Title = ResourceService.FileDialog_SelectCsv
            };

            if (dialog.ShowDialog() != true) return;

            IsImporting = true;
            IsProgressVisible = true;
            _cancellationTokenSource = new CancellationTokenSource();

            try
            {
                var filePath = dialog.FileName;

                StatusMessage = ResourceService.Status_ImportStarted;
                ProgressValue = 0;

                // Импортируем без предварительного подсчета строк
                var importedCount = await ImportCsvStreamingAsync(filePath, _cancellationTokenSource.Token);

                if (!_cancellationTokenSource.IsCancellationRequested)
                {
                    StatusMessage = $"{ResourceService.Status_ImportCompleted} {importedCount:N0} {ResourceService.Import_RecordsCount}";
                    
                    // Updates filters and data
                    _currentPage = 1;
                    LoadFilters();
                    LoadData();
                }
            }
            catch (OperationCanceledException)
            {
                StatusMessage = ResourceService.Status_ImportCancelled;
            }
            catch (Exception ex)
            {
                StatusMessage = $"{ResourceService.Dialog_Error}: {ex.Message}";
            }
            finally
            {
                IsImporting = false;
                IsProgressVisible = false;
                _cancellationTokenSource?.Dispose();
                _cancellationTokenSource = null;
            }
        }

        // Optimized import
        private async Task<int> ImportCsvStreamingAsync(string filePath, CancellationToken cancellationToken)
        {
            using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync(cancellationToken);

            StatusMessage = ResourceService.Status_ClearingData;
            await ClearTableAsync(connection, cancellationToken);

            await CreateTempTableAsync(connection, cancellationToken);

            using var reader = new StreamReader(filePath);     
            await reader.ReadLineAsync();
            
            var dataTable = new DataTable();
            dataTable.Columns.Add("Date", typeof(DateTime));
            dataTable.Columns.Add("FirstName", typeof(string));
            dataTable.Columns.Add("LastName", typeof(string));
            dataTable.Columns.Add("SurName", typeof(string));
            dataTable.Columns.Add("City", typeof(string));
            dataTable.Columns.Add("Country", typeof(string));

            var importedCount = 0;
            var batchCount = 0;
            string? line;
            
            // Reads file one time
            while ((line = await reader.ReadLineAsync()) != null)
            {
                if (cancellationToken.IsCancellationRequested)
                    break;

                var cols = line.Split(';');
                if (cols.Length < 6) continue;

                try
                {
                    var row = dataTable.NewRow();
                    row["Date"] = DateTime.Parse(cols[0].Trim());
                    row["FirstName"] = cols[1].Trim();
                    row["LastName"] = cols[2].Trim();
                    row["SurName"] = cols[3].Trim();
                    row["City"] = cols[4].Trim();
                    row["Country"] = cols[5].Trim();
                    dataTable.Rows.Add(row);

                    importedCount++;
                    batchCount++;

                    if (batchCount >= BATCH_SIZE)
                    {
                        await BulkInsertAsync(connection, dataTable, cancellationToken);
                        
                        // Updates progress
                        StatusMessage = $"{ResourceService.Import_Imported} {importedCount:N0} {ResourceService.Import_RecordsCount}";
                        
                        dataTable.Clear();
                        batchCount = 0;
                    
                        await Task.Delay(1, cancellationToken);
                    }
                }
                catch (FormatException)
                {
                    continue;
                }
            }

            // Final batch and import info 
            if (!cancellationToken.IsCancellationRequested && dataTable.Rows.Count > 0)
            {
                await BulkInsertAsync(connection, dataTable, cancellationToken);
                StatusMessage = $"{ResourceService.Import_Imported} {importedCount:N0} {ResourceService.Import_RecordsCount}";
            }

            if (!cancellationToken.IsCancellationRequested && importedCount > 0)
            {
                StatusMessage = ResourceService.Status_FinalizingImport;
                await MergeTempTableAsync(connection, cancellationToken);
            }

            return importedCount;
        }

        private async Task ClearTableAsync(SqlConnection connection, CancellationToken cancellationToken)
        {
            using var cmd = connection.CreateCommand();
            cmd.CommandText = "TRUNCATE TABLE Records";
            await cmd.ExecuteNonQueryAsync(cancellationToken);
        }

        // Function is used to clear tables
        private async Task CreateTempTableAsync(SqlConnection connection, CancellationToken cancellationToken)
        {
            using var cmd = connection.CreateCommand();
            cmd.CommandText = @"
                IF OBJECT_ID('tempdb..#TempRecords') IS NOT NULL
                    DROP TABLE #TempRecords;
                    
                CREATE TABLE #TempRecords (
                    Date DATETIME,
                    FirstName NVARCHAR(100),
                    LastName NVARCHAR(100),
                    SurName NVARCHAR(100),
                    City NVARCHAR(100),
                    Country NVARCHAR(100)
                )";
            await cmd.ExecuteNonQueryAsync(cancellationToken);
        }

        // Bulk insert is used for more optimized processes
        private async Task BulkInsertAsync(SqlConnection connection, DataTable dataTable, CancellationToken cancellationToken)
        {
            using var bulkCopy = new SqlBulkCopy(connection)
            {
                DestinationTableName = "#TempRecords",
                BatchSize = BATCH_SIZE,
                BulkCopyTimeout = 60
            };

            bulkCopy.ColumnMappings.Add("Date", "Date");
            bulkCopy.ColumnMappings.Add("FirstName", "FirstName");
            bulkCopy.ColumnMappings.Add("LastName", "LastName");
            bulkCopy.ColumnMappings.Add("SurName", "SurName");
            bulkCopy.ColumnMappings.Add("City", "City");
            bulkCopy.ColumnMappings.Add("Country", "Country");

            await bulkCopy.WriteToServerAsync(dataTable, cancellationToken);
        }

        // This function merges tables during bulk inserts
        private async Task MergeTempTableAsync(SqlConnection connection, CancellationToken cancellationToken)
        {
            using var cmd = connection.CreateCommand();
            cmd.CommandText = @"
                INSERT INTO Records (Date, FirstName, LastName, SurName, City, Country)
                SELECT Date, FirstName, LastName, SurName, City, Country
                FROM #TempRecords
                
                DROP TABLE #TempRecords";
            await cmd.ExecuteNonQueryAsync(cancellationToken);
        }

        // Filter
        private void ExecuteFilter(object? parameter)
        {
            _currentPage = 1;
            LoadData();
        }

        // Excel export
        private async void ExecuteExportExcel(object? parameter)
        {
            IsImporting = true;
            try
            {
                await _excelExportService.ExportWithDialogAsync(
                    dateFrom: DateFrom,
                    dateTo: DateTo,
                    city: SelectedCity != ResourceService.Filter_AllCities ? SelectedCity : null,
                    country: SelectedCountry != ResourceService.Filter_AllCountries ? SelectedCountry : null,
                    firstName: string.IsNullOrWhiteSpace(FirstName) ? null : FirstName,
                    lastName: string.IsNullOrWhiteSpace(LastName) ? null : LastName,
                    surName: string.IsNullOrWhiteSpace(SurName) ? null : SurName);

                StatusMessage = ResourceService.Status_ExportExcelCompleted;
            }
            catch (Exception ex)
            {
                StatusMessage = $"{ResourceService.Error_ExportExcel}: {ex.Message}";
            }
            finally
            {
                IsImporting = false;
            }
        }

        // XML export
        private async void ExecuteExportXml(object? parameter)
        {
            IsImporting = true;
            try
            {
                await _xmlExportService.ExportWithDialogAsync(
                    dateFrom: DateFrom,
                    dateTo: DateTo,
                    city: SelectedCity != ResourceService.Filter_AllCities ? SelectedCity : null,
                    country: SelectedCountry != ResourceService.Filter_AllCountries ? SelectedCountry : null,
                    firstName: string.IsNullOrWhiteSpace(FirstName) ? null : FirstName,
                    lastName: string.IsNullOrWhiteSpace(LastName) ? null : LastName,
                    surName: string.IsNullOrWhiteSpace(SurName) ? null : SurName);

                StatusMessage = ResourceService.Status_ExportXmlCompleted;
            }
            catch (Exception ex)
            {
                StatusMessage = $"{ResourceService.Error_ExportXml}: {ex.Message}";
            }
            finally
            {
                IsImporting = false;
            }
        }

        // Loads filters
        private void LoadFilters()
        {
            try
            {
                Cities = new ObservableCollection<string>(
                    _dbContext.Records
                        .Select(r => r.City)
                        .Where(c => c != null)
                        .Distinct()
                        .OrderBy(c => c)
                        .ToList()!);
                Cities.Insert(0, ResourceService.Filter_AllCities);
                SelectedCity = ResourceService.Filter_AllCities;

                Countries = new ObservableCollection<string>(
                    _dbContext.Records
                        .Select(r => r.Country)
                        .Where(c => c != null)
                        .Distinct()
                        .OrderBy(c => c)
                        .ToList()!);
                Countries.Insert(0, ResourceService.Filter_AllCountries);
                SelectedCountry = ResourceService.Filter_AllCountries;
            }
            catch (Exception ex)
            {
                StatusMessage = $"{ResourceService.Error_LoadCities}: {ex.Message}";
            }
        }

        // Loads data with pagination
        public void LoadData()
        {
            try
            {
                _isLoading = true;
                
                // Checks if the current page is valid
                if (_currentPage < 1) _currentPage = 1;
                
                var query = _filterService.ApplyFilters(
                    dateFrom: DateFrom,
                    dateTo: DateTo,
                    city: SelectedCity != ResourceService.Filter_AllCities ? SelectedCity : null,
                    country: SelectedCountry != ResourceService.Filter_AllCountries ? SelectedCountry : null,
                    firstName: string.IsNullOrWhiteSpace(FirstName) ? null : FirstName,
                    lastName: string.IsNullOrWhiteSpace(LastName) ? null : LastName,
                    surName: string.IsNullOrWhiteSpace(SurName) ? null : SurName);

                query = query.OrderBy(r => r.Id);
                
                // Get total count for pagination
                _totalRecords = query.Count();
                
                if (_totalRecords == 0)
                {
                    _totalPages = 0;
                    Records = new ObservableCollection<Record>();
                    StatusMessage = ResourceService.Status_NoData;
                    OnPropertyChanged(nameof(PageInfo));
                    return;
                }
                
                _totalPages = (int)Math.Ceiling((double)_totalRecords / _pageSize);
                
                // Adjust current page if it exceeds total pages
                if (_currentPage > _totalPages) _currentPage = _totalPages;
                
                // Select only one page
                var records = query
                    .Skip((_currentPage - 1) * _pageSize)
                    .Take(_pageSize)
                    .ToList();

                Records = new ObservableCollection<Record>(records);
                
                int startRecord = (_currentPage - 1) * _pageSize + 1;
                int endRecord = Math.Min(_currentPage * _pageSize, _totalRecords);
                StatusMessage = $"{ResourceService.Import_Imported} {startRecord} - {endRecord} {ResourceService.Import_RecordsCount} {ResourceService.Pagination_Of} {_totalRecords}";
                
                // Update pagination UI
                OnPropertyChanged(nameof(CurrentPage));
                OnPropertyChanged(nameof(TotalPages));
                OnPropertyChanged(nameof(PageInfo));
                
                // Update commands state
                CommandManager.InvalidateRequerySuggested();
            }
            // If an error occurs
            catch (Exception ex)
            {
                StatusMessage = $"{ResourceService.Error_LoadData}: {ex.Message}";
            }
            finally
            {
                _isLoading = false;
            }
        }
    }
}