using System;
using System.Windows.Input;

namespace CsvWpfApp.ViewModels
{
    public class RelayCommand : ICommand
    {
        // Action when clicked
        private readonly Action<object?> _execute;
        // Checks if can be clicked
        private readonly Func<object?, bool>? _canExecute;

        public RelayCommand(Action<object?> execute, Func<object?, bool>? canExecute = null)
        {
            _execute = execute ?? throw new ArgumentNullException(nameof(execute));
            _canExecute = canExecute;
        }

        // Checks if a button can be clicked
        public bool CanExecute(object? parameter)
        {
            return _canExecute == null || _canExecute(parameter);
        }

        // Used when a button is clicked
        public void Execute(object? parameter)
        {
            _execute(parameter);
        }

        // Checks if CanExecute was changed
        public event EventHandler? CanExecuteChanged
        {
            add { CommandManager.RequerySuggested += value; }
            remove { CommandManager.RequerySuggested -= value; }
        }
    }
}