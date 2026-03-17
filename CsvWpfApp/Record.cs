namespace CsvWpfApp
{
public class Record
{
    public int Id { get; set; }
    public DateTime Date { get; set; }
    public string FirstName { get; set; } = null!;
    public string LastName { get; set; } = null!;
    public string SurName { get; set; } = null!;
    public string City { get; set; } = null!;
    public string Country { get; set; } = null!;
}
}