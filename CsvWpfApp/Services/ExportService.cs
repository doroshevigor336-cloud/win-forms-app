using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using CsvWpfApp.Models;

namespace CsvWpfApp.Services
{

    // A basic class for other classes used in export services
    public abstract class ExportService
    {
        protected readonly FilterService _filterService;
        
        protected ExportService(FilterService filterService)
        {
            _filterService = filterService;
        }
        
        /* 
        The record is used here because parameters cant be changed,
        parameters can be used as separated variables,
        values of the parameters are automatically converted to strings
        and the realisation is simple
        */
        public record ExportParams(
            string FilePath,
            DateTime? DateFrom = null,
            DateTime? DateTo = null,
            string? City = null,
            string? LastName = null,
            string? FirstName = null,
            string? Country = null,
            string? SurName = null);

        // New method with record
        public abstract Task<bool> ExportAsync(ExportParams parameters);
        
        // Method for getting requests
        protected IQueryable<Record> GetFilteredQuery(
            DateTime? dateFrom = null,
            DateTime? dateTo = null,
            string? city = null,
            string? lastName = null,
            string? firstName = null,
            string? country = null,
            string? surName = null)
        {
            return _filterService.ApplyFilters(
                dateFrom, dateTo, city, lastName, firstName, country, surName);
        }
    }
}