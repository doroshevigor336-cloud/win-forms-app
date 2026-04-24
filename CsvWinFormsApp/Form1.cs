using System;
using System.Data;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Data.SqlClient;
using CsvWinFormsApp.Services;
using Microsoft.Extensions.Configuration;

namespace CsvWinFormsApp
{
    public partial class Form1 : Form
    {
        private readonly string _connectionString = null!;
        private Stopwatch _stopwatch = null!;
        private CancellationTokenSource _cancellationTokenSource = null!;
        private AppDbContext _dbContext;
        
        // Initialization of services
        private FilterService _filterService;
        private ExcelExportService _excelExportService;
        private XmlExportService _xmlExportService;
        
        // Pagination fields
        private int _currentPage = 1;
        private int _pageSize = 100;
        private int _totalPages;
        private int _totalRecords;
        private bool _isLoading = false;
        
        public Form1()
        {
            // Initializes components from the designer
            InitializeComponent();
            
            // Uses an event for changing language
            Program.LanguageChanged += (s, e) => UpdateUILanguage();
            
            // Setup pagination events
            SetupPaginationEvents();
            
            // Initialize pagination controls
            numPage.Minimum = 1;
            numPage.Maximum = 1;
            numPage.Value = 1;
            
            // Connection to a database with appsettings file
            var configuration = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
            .Build();
        
            _connectionString = configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string not found");
            _dbContext = new AppDbContext();
            
            // Initialization of services
            _filterService = new FilterService(_dbContext);
            _excelExportService = new ExcelExportService(_filterService);
            _xmlExportService = new XmlExportService(_filterService);
            
            // Initialize UI language
            UpdateUILanguage();
        }
        
        private void SetRussianLanguage(object sender, EventArgs e)
        {
            Program.ChangeLanguage("ru-RU");
        }

        private void SetEnglishLanguage(object sender, EventArgs e)
        {
            Program.ChangeLanguage("en-US");
        }
        
        private void UpdateUILanguage()
        {
            // Window title
            this.Text = ResourceService.MainWindow_Title;
            
            // Language buttons
            btnRussian.Text = ResourceService.Language_Russian;
            btnEnglish.Text = ResourceService.Language_English;
            
            // Main buttons
            btnImport.Text = ResourceService.Import_Button;
            btnCancel.Text = ResourceService.Cancel_Button;
            btnExportExcel.Text = ResourceService.ExportExcel_Button;
            btnExportXML.Text = ResourceService.ExportXml_Button;
            btnFilter.Text = ResourceService.Filter_Button;
            
            // Filter labels
            lblFirstName.Text = ResourceService.Filter_FirstName;
            lblLastName.Text = ResourceService.Filter_LastName;
            lblSurName.Text = ResourceService.Filter_SurName;
            lblCity.Text = ResourceService.Filter_City;
            lblCountry.Text = ResourceService.Filter_Country;
            lblDateFrom.Text = ResourceService.Filter_DateFrom;
            lblDateTo.Text = ResourceService.Filter_DateTo;
            
            // Status label
            lblStatus.Text = ResourceService.Status_Ready;
            
            // Pagination buttons
            btnPrev.Text = ResourceService.Pagination_Prev;
            btnNext.Text = ResourceService.Pagination_Next;
            
            // ComboBox items
            if (comboBoxCity.Items.Count > 0)
            {
                string? selectedCity = comboBoxCity.SelectedItem?.ToString();
                comboBoxCity.Items[0] = ResourceService.Filter_AllCities;
                if (selectedCity == "(Все города)" || selectedCity == "(All cities)")
                    comboBoxCity.SelectedItem = ResourceService.Filter_AllCities;
            }
            
            if (comboBoxCountry.Items.Count > 0)
            {
                string? selectedCountry = comboBoxCountry.SelectedItem?.ToString();
                comboBoxCountry.Items[0] = ResourceService.Filter_AllCountries;
                if (selectedCountry == "(Все страны)" || selectedCountry == "(All countries)")
                    comboBoxCountry.SelectedItem = ResourceService.Filter_AllCountries;
            }
            
            // Updates info
            UpdatePaginationUI();
        }
        
        // Setup pagination events
        private void SetupPaginationEvents()
        {
            btnPrev.Click += BtnPrev_Click;
            btnNext.Click += BtnNext_Click;
            numPage.ValueChanged += NumPage_ValueChanged;
        }
        
        // Previous page
        private void BtnPrev_Click(object? sender, EventArgs e)
        {
            if (_isLoading) return;
            if (_currentPage > 1)
            {
                _currentPage--;
                LoadData();
            }
        }
        
        // Next page
        private void BtnNext_Click(object? sender, EventArgs e)
        {
            if (_isLoading) return;
            if (_currentPage < _totalPages)
            {
                _currentPage++;
                LoadData();
            }
        }
        
        // Page number
        private void NumPage_ValueChanged(object? sender, EventArgs e)
        {
            if (_isLoading) return;
            int newPage = (int)numPage.Value;
            if (newPage >= 1 && newPage <= _totalPages && newPage != _currentPage)
            {
                _currentPage = newPage;
                LoadData();
            }
        }
        
        // Update pagination controls state
        private void UpdatePaginationUI()
        {
            if (_totalPages == 0)
            {
                btnPrev.Enabled = false;
                btnNext.Enabled = false;
                lblPageInfo.Text = $"{ResourceService.Pagination_Page} 0 {ResourceService.Pagination_Of} 0";
                return;
            }
            
            btnPrev.Enabled = _currentPage > 1;
            btnNext.Enabled = _currentPage < _totalPages;
            lblPageInfo.Text = $"{ResourceService.Pagination_Page} {_currentPage} {ResourceService.Pagination_Of} {_totalPages}";
            
            _isLoading = true;
            numPage.Minimum = 1;
            numPage.Maximum = _totalPages;
            numPage.Value = _currentPage;
            _isLoading = false;
        }
        
        // Loads Form1 and sets up filters
        private void Form1_Load(object sender, EventArgs e)
        {
            // Sets up data filter
            dateTimePickerFrom.Value = DateTime.Today.AddMonths(-1);
            dateTimePickerTo.Value = DateTime.Today;
            
            // Sets up city and country filters
            LoadCitiesForFilter();
            LoadCountriesForFilter();
            
            // Sets up data
            LoadData();
        }
        
        // Uses Entity Framework to create SQL request and set up the ComboBox for city filters
        private void LoadCitiesForFilter()
        {
            try
            {
                var cities = _dbContext.Records
                    .Select(r => r.City)
                    .Distinct()
                    .OrderBy(c => c)
                    .ToList();
                
                comboBoxCity.Items.Clear();
                comboBoxCity.Items.Add(ResourceService.Filter_AllCities);
                comboBoxCity.Items.AddRange(cities.ToArray());
                comboBoxCity.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"{ResourceService.Error_LoadCities}: {ex.Message}", 
                    ResourceService.Dialog_Error, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        
        // Uses Entity Framework to create SQL request and set up the ComboBox for country filters
        private void LoadCountriesForFilter()
        {
            try
            {
                var countries = _dbContext.Records
                    .Select(r => r.Country)
                    .Distinct()
                    .OrderBy(c => c)
                    .ToList();
                
                comboBoxCountry.Items.Clear();
                comboBoxCountry.Items.Add(ResourceService.Filter_AllCountries);
                comboBoxCountry.Items.AddRange(countries.ToArray());
                comboBoxCountry.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"{ResourceService.Error_LoadCountries}: {ex.Message}", 
                    ResourceService.Dialog_Error, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        
        private void LoadData()
        {
            try
            {
                _isLoading = true;
                
                // Checks if the page is valid
                if (_currentPage < 1) _currentPage = 1;
                
                // Uses filters to select correct data with all fields
                var query = _filterService.ApplyFilters(
                    dateFrom: dateTimePickerFrom.Value,
                    dateTo: dateTimePickerTo.Value,
                    city: comboBoxCity.SelectedIndex > 0 ? comboBoxCity.Text : null,
                    country: comboBoxCountry.SelectedIndex > 0 ? comboBoxCountry.Text : null,
                    firstName: !string.IsNullOrWhiteSpace(txtFirstName.Text) ? txtFirstName.Text : null,
                    lastName: !string.IsNullOrWhiteSpace(txtLastName.Text) ? txtLastName.Text : null,
                    surName: !string.IsNullOrWhiteSpace(txtSurName.Text) ? txtSurName.Text : null);

                query = query.OrderBy(r => r.Id);
                
                // Get total count for pagination
                _totalRecords = query.Count();
                
                if (_totalRecords == 0)
                {
                    _totalPages = 0;
                    dataGridView.DataSource = null;
                    lblStatus.Text = ResourceService.Status_NoData;
                    UpdatePaginationUI();
                    return;
                }
                
                _totalPages = (int)Math.Ceiling((double)_totalRecords / _pageSize);
                
                // Changes the current page if it's not valid
                if (_currentPage > _totalPages) _currentPage = _totalPages;
                
                // Select only one page
                var records = query
                    .Skip((_currentPage - 1) * _pageSize)
                    .Take(_pageSize)
                    .ToList();
                
                // Sets up DataGrid
                dataGridView.DataSource = records;
                dataGridView.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
                
                int startRecord = (_currentPage - 1) * _pageSize + 1;
                int endRecord = Math.Min(_currentPage * _pageSize, _totalRecords);
                lblStatus.Text = $"{ResourceService.Import_Imported} {startRecord} - {endRecord} {ResourceService.Import_RecordsCount} {ResourceService.Pagination_Of} {_totalRecords}";
                
                // Update pagination UI
                UpdatePaginationUI();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"{ResourceService.Error_LoadData}: {ex.Message}", 
                    ResourceService.Dialog_Error, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                _isLoading = false;
            }
        }
        
        // This function imports data if the button is pressed
        private async void btnImport_Click(object sender, EventArgs e)
        {
            using var ofd = new OpenFileDialog();
            ofd.Filter = "CSV files (*.csv)|*.csv|All files (*.*)|*.*";
            ofd.Title = ResourceService.FileDialog_SelectCsv;
            
            if (ofd.ShowDialog() != DialogResult.OK) return;
            
            var path = ofd.FileName;
            
            // UI changes
            btnImport.Enabled = false;
            btnCancel.Enabled = true;
            progressBar.Visible = true;
            progressBar.Value = 0;
            lblStatus.Text = ResourceService.Status_ImportStarted;
            
            _stopwatch = Stopwatch.StartNew();
            _cancellationTokenSource = new CancellationTokenSource();
            
            try
            {
                // Используем потоковый импорт без предварительного подсчета строк
                var importedCount = await ImportCsvStreamingAsync(path, _cancellationTokenSource.Token);
                
                if (!_cancellationTokenSource.IsCancellationRequested)
                {
                    _stopwatch.Stop();
                    lblStatus.Text = $"{ResourceService.Status_ImportCompleted} {_stopwatch.Elapsed:mm\\:ss}";
                    MessageBox.Show($"{ResourceService.Dialog_ImportSuccess} {importedCount:N0} {ResourceService.Import_RecordsCount}", 
                        ResourceService.Dialog_Info, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    
                    // Reset to first page after import
                    _currentPage = 1;
                    
                    // Updates data and filters
                    LoadCitiesForFilter();
                    LoadCountriesForFilter();
                    LoadData();
                }
            }
            // Stops if import is cancelled
            catch (OperationCanceledException)
            {
                lblStatus.Text = ResourceService.Status_ImportCancelled;
            }
            // Stops in case of an error
            catch (Exception ex)
            {
                lblStatus.Text = $"{ResourceService.Dialog_Error}: {ex.Message}";
                MessageBox.Show($"{ResourceService.Error_Import}: {ex.Message}", 
                    ResourceService.Dialog_Error, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                // UI changes
                btnImport.Enabled = true;
                btnCancel.Enabled = false;
                progressBar.Visible = false;
                _cancellationTokenSource?.Dispose();
            }
        }
        
        // Потоковый импорт - читает файл один раз без загрузки в память
        private async Task<int> ImportCsvStreamingAsync(string filePath, CancellationToken cancellationToken)
        {
            // Uses smaller temporary tables for more optimized import
            const int batchSize = 5000;
            
            using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync(cancellationToken);
            
            // Clears previous temporary table
            lblStatus.Text = ResourceService.Status_ClearingData;
            await ClearTableAsync(connection, cancellationToken);
            
            // Creates a new table
            await CreateTempTableAsync(connection, cancellationToken);
            
            using var reader = new StreamReader(filePath);
            
            // Skips headlines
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
            
            // Единственный проход по файлу - читаем строку за строкой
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
                    
                    if (batchCount >= batchSize)
                    {
                        await BulkInsertAsync(connection, dataTable, cancellationToken);
                        
                        // Примерный прогресс (без точного totalLines для избежания двойного чтения)
                        progressBar.Value = Math.Min(100, (int)((double)importedCount / (importedCount + 1000) * 100));
                        lblStatus.Text = $"{ResourceService.Import_Imported} {importedCount:N0} {ResourceService.Import_RecordsCount}";
                        
                        dataTable.Clear();
                        batchCount = 0;
                        
                        // Даем UI подышать
                        await Task.Delay(1, cancellationToken);
                    }
                }
                catch (FormatException)
                {
                    continue;
                }
            }
            
            // If there is any data left, works with it
            if (!cancellationToken.IsCancellationRequested && dataTable.Rows.Count > 0)
            {
                await BulkInsertAsync(connection, dataTable, cancellationToken);
                
                // Updates UI
                progressBar.Value = Math.Min(100, (int)((double)importedCount / (importedCount + 1000) * 100));
                lblStatus.Text = $"{ResourceService.Import_Imported} {importedCount:N0} {ResourceService.Import_RecordsCount}";
            }
            
            // Imports data from the temporary table to the main table
            if (!cancellationToken.IsCancellationRequested && importedCount > 0)
            {
                lblStatus.Text = ResourceService.Status_FinalizingImport;
                await MergeTempTableAsync(connection, cancellationToken);
            }
            
            return importedCount;
        }
        
        // This function clears the table
        private async Task ClearTableAsync(SqlConnection connection, CancellationToken cancellationToken)
        {
            using var cmd = connection.CreateCommand();
            cmd.CommandText = "TRUNCATE TABLE Records";
            await cmd.ExecuteNonQueryAsync(cancellationToken);
        }
        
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
        

        // Copies data from one table to another
        private async Task BulkInsertAsync(SqlConnection connection, DataTable dataTable, CancellationToken cancellationToken)
        {
            using var bulkCopy = new SqlBulkCopy(connection)
            {
                DestinationTableName = "#TempRecords",
                BatchSize = 5000,
                BulkCopyTimeout = 60
            };
            
            // Links columns
            bulkCopy.ColumnMappings.Add("Date", "Date");
            bulkCopy.ColumnMappings.Add("FirstName", "FirstName");
            bulkCopy.ColumnMappings.Add("LastName", "LastName");
            bulkCopy.ColumnMappings.Add("SurName", "SurName");
            bulkCopy.ColumnMappings.Add("City", "City");
            bulkCopy.ColumnMappings.Add("Country", "Country");
            
            // Copies all data using only one operation
            await bulkCopy.WriteToServerAsync(dataTable, cancellationToken);
        }
        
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
        
        private void BtnCancel_Click(object sender, EventArgs e)
        {

            // Cancels import if the button is pressed
            _cancellationTokenSource?.Cancel();
            btnCancel.Enabled = false;
        }
        
        private void btnFilter_Click(object sender, EventArgs e)
        {
            _currentPage = 1;
            LoadData();
        }
        
        private async void btnExportExcel_Click(object sender, EventArgs e)
        {

            // Blocks the button
            btnExportExcel.Enabled = false;
            
            try
            {

                // Uses the export service with filters from the main table
                var success = await _excelExportService.ExportWithDialogAsync(
                    dateFrom: dateTimePickerFrom.Value,
                    dateTo: dateTimePickerTo.Value,
                    city: comboBoxCity.SelectedIndex > 0 ? comboBoxCity.Text : null,
                    country: comboBoxCountry.SelectedIndex > 0 ? comboBoxCountry.Text : null,
                    firstName: !string.IsNullOrWhiteSpace(txtFirstName.Text) ? txtFirstName.Text : null,
                    lastName: !string.IsNullOrWhiteSpace(txtLastName.Text) ? txtLastName.Text : null,
                    surName: !string.IsNullOrWhiteSpace(txtSurName.Text) ? txtSurName.Text : null);
                
                if (success)
                {

                    // Shows up in case of a success
                    MessageBox.Show(ResourceService.Dialog_ExportExcelSuccess, 
                        ResourceService.Dialog_Info, MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                
                // Shows up in case of an error
                MessageBox.Show($"{ResourceService.Error_ExportExcel}: {ex.Message}", 
                    ResourceService.Dialog_Error, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {

                // Enables the button again
                btnExportExcel.Enabled = true;
            }
        }
        
        private async void btnExportXML_Click(object sender, EventArgs e)
        {

            // Block the button
            btnExportXML.Enabled = false;
            
            try
            {
                // Uses the export service with filters from the main table
                var success = await _xmlExportService.ExportWithDialogAsync(
                    dateFrom: dateTimePickerFrom.Value,
                    dateTo: dateTimePickerTo.Value,
                    city: comboBoxCity.SelectedIndex > 0 ? comboBoxCity.Text : null,
                    country: comboBoxCountry.SelectedIndex > 0 ? comboBoxCountry.Text : null,
                    firstName: !string.IsNullOrWhiteSpace(txtFirstName.Text) ? txtFirstName.Text : null,
                    lastName: !string.IsNullOrWhiteSpace(txtLastName.Text) ? txtLastName.Text : null,
                    surName: !string.IsNullOrWhiteSpace(txtSurName.Text) ? txtSurName.Text : null);
                
                if (success)
                {

                    // Shows up in case of a success
                    MessageBox.Show(ResourceService.Dialog_ExportXmlSuccess, 
                        ResourceService.Dialog_Info, MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {

                // Shows up in case of an error
                MessageBox.Show($"{ResourceService.Error_ExportXml}: {ex.Message}", 
                    ResourceService.Dialog_Error, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {

                // Enables the button again
                btnExportXML.Enabled = true;
            }
        }
        
        // Clears everything on exit
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            _cancellationTokenSource?.Dispose();
            _dbContext?.Dispose();
            base.OnFormClosing(e);
        }
    }
}