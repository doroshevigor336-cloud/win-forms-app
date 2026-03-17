using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml;
using Microsoft.EntityFrameworkCore;

namespace CsvWinFormsApp.Services
{
    // Inherits the abstract class
    public class XmlExportService : ExportService
    {

        // Main class fields
        private const int FIXED_BATCH_SIZE = 50000;
        private XmlWriter? _xmlWriter;
        private XmlProgressForm? _progressForm;
        private int _totalRecords;
        private int _processedRecords;
        private bool _cancelled;
        
        public XmlExportService(FilterService filterService) 
            : base(filterService)
        {
        }
        
        // ExportAsync was changed to use the record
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
                
                // Creates a progress form with 0 progress
                _progressForm = new XmlProgressForm("Экспорт в XML", 0, this);
                _progressForm.Show();
                
                // Exports with batches for more optimized process
                var success = await ExportWithFixedBatchesAsync(parameters.FilePath, query);
                
                _progressForm?.Close();

                // If cancelled
                if (_cancelled)
                {
                    try { if (File.Exists(parameters.FilePath)) File.Delete(parameters.FilePath); } catch { }
                }
                
                return success && !_cancelled;
            }

            // If error occurs
            catch (Exception ex)
            {
                _progressForm?.Close();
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
                        
                        if (batch.Count == 0)
                        { 
                            // Tells that there is no more data
                            hasMoreData = false;
                            break;
                        }

                        WriteBatchToXml(batch);
                        
                        skip += batch.Count;
                        _processedRecords += batch.Count;
                        _totalRecords = skip;

                        _progressForm?.UpdateProgress(_processedRecords, _totalRecords);
                        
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
            using var saveDialog = new SaveFileDialog
            {
                Filter = "XML файлы (*.xml)|*.xml",
                DefaultExt = "xml",
                FileName = $"export_{DateTime.Now:yyyyMMdd_HHmmss}.xml",
                Title = "Экспорт в XML"
            };
            
            // Uses parameters from the record
            if (saveDialog.ShowDialog() == DialogResult.OK)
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
        
        // A class used for displaying progress
        private class XmlProgressForm : Form
        {
            private ProgressBar? _progressBar;
            private Label? _lblStatus;
            private readonly XmlExportService _parentService;
    
            public XmlProgressForm(string title, int totalRecords, XmlExportService parentService)
            {
                _parentService = parentService;
                InitializeComponent(title, totalRecords);

                // Export cancellation
                this.FormClosing += (s, e) =>
                {
                    if (e.CloseReason == CloseReason.UserClosing)
                    {
                        var result = MessageBox.Show("Отменить экспорт?", 
                            "Подтверждение", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                        if (result == DialogResult.Yes)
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
    
            private void InitializeComponent(string title, int totalRecords)
            {
                this.Text = title;
                this.Size = new System.Drawing.Size(400, 130);
                this.FormBorderStyle = FormBorderStyle.FixedDialog;
                this.StartPosition = FormStartPosition.CenterParent;
                this.ControlBox = false;
        
                _lblStatus = new Label
                {
                    Location = new System.Drawing.Point(20, 20),
                    Size = new System.Drawing.Size(360, 20),
                    Text = "Начало экспорта"
                };
        
                _progressBar = new ProgressBar
                {
                    Location = new System.Drawing.Point(20, 50),
                    Size = new System.Drawing.Size(360, 30),
                    // Updates an amount of all records
                    Maximum = totalRecords > 0 ? totalRecords : 100
                };
        
                this.Controls.Add(_lblStatus);
                this.Controls.Add(_progressBar);
            }

            // Updates progress during export
            public void UpdateProgress(int current, int total)
            {
            if (this.InvokeRequired)
            {
                this.Invoke(new Action(() => UpdateProgress(current, total)));
                return;
            }

            // Updates maximum amount of records
            if (_progressBar.Maximum != total && total > 0)
            {
                _progressBar.Maximum = total;
            }

            if (_progressBar != null)
                _progressBar.Value = Math.Min(current, _progressBar.Maximum);
        
            if (_lblStatus != null)
                _lblStatus.Text = $"Экспортировано: {current:N0} / {total:N0}";
            }
        }
    }
}