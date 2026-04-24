using System.ComponentModel;

namespace Demo.WPF
{
    public class Record
    {
        //[DisplayName("Номер")]
        public int Id { get; set; }
        //[DisplayName("Дата")]
        //[DisplayFormat(DataFormatString = "{0:dd.MM.yyyy}")]
        public DateTime Date { get; set; }
        //[DisplayName("Имя")]
        public string FirstName { get; set; } = null!;
        //[DisplayName("Фамилия")]
        public string LastName { get; set; } = null!;
        //[DisplayName("Отчество")]
        public string SurName { get; set; } = null!;
        //[DisplayName("Город")]
        public string City { get; set; } = null!;
        //[DisplayName("Страна")]
        public string Country { get; set; } = null!;
    }
}