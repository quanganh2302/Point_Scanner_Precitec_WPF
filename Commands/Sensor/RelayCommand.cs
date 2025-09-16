using System;
using System.Threading.Tasks;
using System.Windows.Input;

namespace PointScanner.Commands.Sensor
{
    public class RelayCommand : ICommand
    {
        private readonly Func<object?, Task>? _execAsync;
        private readonly Action<object?>? _exec;
        private readonly Predicate<object?>? _canExec;

        public RelayCommand(Action<object?> execute, Predicate<object?>? canExecute = null)
        {
            _exec = execute; _canExec = canExecute;
        }

        public RelayCommand(Func<object?, Task> executeAsync, Predicate<object?>? canExecute = null)
        {
            _execAsync = executeAsync; _canExec = canExecute;
        }

        public bool CanExecute(object? parameter) => _canExec?.Invoke(parameter) ?? true;

        public async void Execute(object? parameter)
        {
            if (_exec != null) _exec(parameter);
            else if (_execAsync != null) await _execAsync(parameter);
        }

        public event EventHandler? CanExecuteChanged;
        public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
    }
}