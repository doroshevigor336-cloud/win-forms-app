using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Xml;
using Microsoft.EntityFrameworkCore;
using Demo.WPF.Models;
using Demo.WPF.Services;

namespace Demo.WPF.Services
{
    // Inherits the abstract class
    public class XmlExportService : ExportService
    {

        // Main class fields
        private const int FIXED_BATCH_SIZE = 50000;
        private XmlWriter? _xmlWriter;
        // Changed to the window instead of the form
        private XmlProgressWindow? _progressWindow;
        private int _totalRecords;
        private int _processedRecords;
        private bool _cancelled;
        
        public XmlExportService(FilterService filterService) 
            : base(filterService)
        {
        }
        
        internal bool IsCancelled => _cancelled;
        
        public override async Task<bool> ExportAsync(ExportParams parameters)
        {
            try
            {

                // Gets a filtered query
                var query = GetFilteredQuery(
                    parameters.DateFrom,
                    parameters.DateTo,
                    parameters.City,
                    parameters.LastName,
                    parameters.FirstName,
                    parameters.Country,
                    parameters.SurName);
                
                // Creates a progress window with 0 progress
                _progressWindow = new XmlProgressWindow(ResourceService.Dialog_Info, 0, this);
                _progressWindow.Show();
                
                // Exports with batches for more optimized process
                var success = await ExportWithFixedBatchesAsync(parameters.FilePath, query);
                
                _progressWindow?.Close();

                // If cancelled
                if (_cancelled)
                {
                    try { if (File.Exists(parameters.FilePath)) File.Delete(parameters.FilePath); } catch { }
                }
                
                return success && !_cancelled;
            }

            // If error occurs
            catch (Exception)
            {
                _progressWindow?.Close();
                return false;
            }
        }
        
        private async Task<bool> ExportWithFixedBatchesAsync(
            string filePath,
            IQueryable<Record> query)
        {
            _cancelled = false;
            _processedRecords = 0;
            _totalRecords = 0;
            
            try
            {
                var settings = new XmlWriterSettings
                {
                    Encoding = Encoding.UTF8,
                    Indent = true,
                    IndentChars = "  ",
                    CloseOutput = true
                };
                
                // Creates a new XML file
                using (_xmlWriter = XmlWriter.Create(filePath, settings))
                {
                    _xmlWriter.WriteStartDocument();
                    _xmlWriter.WriteStartElement("TestProgram");

                    query = query.OrderBy(r => r.Id);
                    
                    int skip = 0;
                    bool hasMoreData = true;
                    
                    // An algorithm creates groups of data (batches) for optimization
                    while (hasMoreData && !_cancelled)
                    {
                        var batch = await query
                            .Skip(skip)
                            .Take(FIXED_BATCH_SIZE)
                            .ToListAsync();
                        
                        if (batch.Count == 0){
                            // Tells that there is no more data
                            hasMoreData = false;
                            break;
                        }

                        WriteBatchToXml(batch);
                        
                        skip += batch.Count;
                        _processedRecords += batch.Count;
                        _totalRecords = skip;
                        
                        _progressWindow?.UpdateProgress(_processedRecords, _totalRecords);
                        
                        batch.Clear();
                    }
                    
                    if (!_cancelled)
                    {
                        _xmlWriter.WriteEndElement();
                        _xmlWriter.WriteEndDocument();
                    }
                }
                
                return !_cancelled;
            }
            catch (Exception)
            {
                return false;
            }
        }
        
        // Writes batches to XML
        private void WriteBatchToXml(System.Collections.Generic.List<Record> batch)
        {
            foreach (var record in batch)
            {
                if (_cancelled) break;
                
                _xmlWriter!.WriteStartElement("Record");
                _xmlWriter.WriteAttributeString("id", record.Id.ToString());
                
                _xmlWriter.WriteElementString("Date", record.Date.ToString("yyyy-MM-dd"));
                _xmlWriter.WriteElementString("FirstName", record.FirstName);
                _xmlWriter.WriteElementString("LastName", record.LastName);
                _xmlWriter.WriteElementString("SurName", record.SurName ?? "");
                _xmlWriter.WriteElementString("City", record.City);
                _xmlWriter.WriteElementString("Country", record.Country);
                
                _xmlWriter.WriteEndElement();
            }
        }
        
        // Cancellation method
        public void CancelExport()
        {
            _cancelled = true;
        }
        
        // A dialog window
        public async Task<bool> ExportWithDialogAsync(
            DateTime? dateFrom = null,
            DateTime? dateTo = null,
            string? city = null,
            string? lastName = null,
            string? firstName = null,
            string? country = null,
            string? surName = null)
        {
            // Changed to WPF
            var saveDialog = new Microsoft.Win32.SaveFileDialog 
            {
                Filter = "XML файлы (*.xml)|*.xml",
                DefaultExt = "xml",
                FileName = $"export_{DateTime.Now:yyyyMMdd_HHmmss}.xml",
                Title = ResourceService.FileDialog_ExportXml
            };
            
            if (saveDialog.ShowDialog() == true)
            {
                var parameters = new ExportParams(
                    FilePath: saveDialog.FileName,
                    DateFrom: dateFrom,
                    DateTo: dateTo,
                    City: city,
                    LastName: lastName,
                    FirstName: firstName,
                    Country: country,
                    SurName: surName);
        
                return await ExportAsync(parameters);
            }
            
            return false;
        }
        
        // A class used for displaying progress for WPF
        private class XmlProgressWindow : Window
        {
            private ProgressBar? _progressBar;
            private Label? _lblStatus;
            private readonly XmlExportService _parentService;
    
            public XmlProgressWindow(string title, int totalRecords, XmlExportService parentService)
            {
                _parentService = parentService ?? throw new ArgumentNullException(nameof(parentService));
                
                this.Title = title;
                this.Width = 400;
                this.Height = 130;
                this.ResizeMode = ResizeMode.NoResize;
                this.WindowStartupLocation = WindowStartupLocation.CenterOwner;
                this.SizeToContent = SizeToContent.Manual;
                
                // Creates a container for the elements
                var grid = new Grid();
                grid.Margin = new Thickness(20);
                
                // Rows
                grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                
                _lblStatus = new Label
                {
                    Content = ResourceService.Status_ImportStarted,
                    HorizontalAlignment = HorizontalAlignment.Center
                };
                Grid.SetRow(_lblStatus, 0);
                grid.Children.Add(_lblStatus);
        
                _progressBar = new ProgressBar
                {
                    Height = 30,
                    // Updates an amount of all records
                    Maximum = totalRecords > 0 ? totalRecords : 100,
                    Margin = new Thickness(0, 10, 0, 0)
                };
                Grid.SetRow(_progressBar, 1);
                grid.Children.Add(_progressBar);
                
                this.Content = grid;

                // Export cancellation
                this.Closing += (s, e) =>
                {
                    if (!_parentService.IsCancelled)
                    {
                        var result = MessageBox.Show(ResourceService.Dialog_ConfirmCancel, 
                            ResourceService.Dialog_Info, MessageBoxButton.YesNo, MessageBoxImage.Question);
                        if (result == MessageBoxResult.Yes)
                        {
                            _parentService.CancelExport();
                        }
                        else
                        {
                            e.Cancel = true;
                        }
                    }
                };
            }
    
            // Updates progress during export
            public void UpdateProgress(int current, int total)
            {
                if (!this.Dispatcher.CheckAccess())
                {
                    this.Dispatcher.Invoke(() => UpdateProgress(current, total));
                    return;
                }
        
                // Updates maximum amount of records
                if (_progressBar != null)
                {
                    if (_progressBar.Maximum != total && total > 0)
                    {
                        _progressBar.Maximum = total;
                    }
                }

                if (_progressBar != null)
                    _progressBar.Value = Math.Min(current, (int)_progressBar.Maximum);
        
                if (_lblStatus != null)
                    _lblStatus.Content = $"{ResourceService.Import_Imported}: {current:N0} / {total:N0}";
            }
        }
    }
}