using System;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using Demo.WPF.Models;
using Demo.WPF.Services;

namespace Demo.WPF.Services
{
    public class FilterService
    {
        private readonly AppDbContext _context;
        
        public FilterService(AppDbContext context)
        {
            _context = context;
        }
        
        public IQueryable<Record> ApplyFilters(
            DateTime? dateFrom = null,
            DateTime? dateTo = null,
            string? city = null,
            string? lastName = null,
            string? firstName = null,
            string? country = null,
            string? surName = null)
        {
            string checkFilter = ResourceService.Filter_AllCities;

            // Initializes a request
            var query = _context.Records.AsNoTracking().AsQueryable();
            
            // Filters 'date from'
            if (dateFrom.HasValue && dateFrom.Value != DateTime.MinValue)
            {
                query = query.Where(r => r.Date >= dateFrom.Value.Date);
            }
            
            // Filters 'date to'
            if (dateTo.HasValue && dateTo.Value != DateTime.MaxValue)
            {
                query = query.Where(r => r.Date <= dateTo.Value.Date.AddDays(1).AddSeconds(-1));
            }
            
            // Filters using cities
            if (!string.IsNullOrWhiteSpace(city) && !string.Equals(city, checkFilter, StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(r => r.City.Contains(city));
            }
            
            // Filters using last name
            if (!string.IsNullOrWhiteSpace(lastName))
            {
                query = query.Where(r => r.LastName.Contains(lastName));
            }
            
            // Filters using first name
            if (!string.IsNullOrWhiteSpace(firstName))
            {
                query = query.Where(r => r.FirstName.Contains(firstName));
            }
            
            // Filters using country
            if (!string.IsNullOrWhiteSpace(country))
            {
                query = query.Where(r => r.Country.Contains(country));
            }
            
            // Filters using surname
            if (!string.IsNullOrWhiteSpace(surName))
            {
                query = query.Where(r => r.SurName.Contains(surName));
            }
            
            return query.OrderByDescending(r => r.Date);
        }
    }
}