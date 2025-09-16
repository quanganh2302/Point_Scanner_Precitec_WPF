using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;

namespace PointScanner.Commands
{
    public sealed class AsyncRelayCommand : ICommand
    {
        private readonly Func<object?, CancellationToken, Task> _executeAsync;
        private readonly Func<object?, bool>? _canExecute;
        private readonly bool _allowConcurrent;
        private CancellationTokenSource? _cts;

        public AsyncRelayCommand(
            Func<object?, CancellationToken, Task> executeAsync,
            Func<object?, bool>? canExecute = null,
            bool allowConcurrentExecutions = false)
        {
            _executeAsync = executeAsync ?? throw new ArgumentNullException(nameof(executeAsync));
            _canExecute = canExecute;
            _allowConcurrent = allowConcurrentExecutions;
        }

        public bool IsExecuting { get; private set; }
        public Exception? LastException { get; private set; }

        public bool CanExecute(object? parameter)
        {
            var ok = _canExecute?.Invoke(parameter) ?? true;
            if (!ok) return false;
            if (!_allowConcurrent && IsExecuting) return false;
            return true;
        }

        public event EventHandler? CanExecuteChanged;

        public async void Execute(object? parameter)
        {
            if (!CanExecute(parameter)) return;

            LastException = null;
            IsExecuting = true;
            RaiseCanExecuteChanged();

            _cts = new CancellationTokenSource();
            try
            {
                await _executeAsync(parameter, _cts.Token);
            }
            catch (OperationCanceledException)
            {
            
            }
            catch (Exception ex)
            {
                LastException = ex;
                System.Diagnostics.Debug.WriteLine(ex);
            }
            finally
            {
                IsExecuting = false;
                _cts.Dispose();
                _cts = null;
                RaiseCanExecuteChanged();
                _cancelCommand?.RaiseCanExecuteChanged();
            }
        }

        public void Cancel() => _cts?.Cancel();

        public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);

        
        private RelayCommand? _cancelCommand;
        public ICommand CancelCommand => _cancelCommand ??= new RelayCommand(_ => Cancel(), _ => IsExecuting);
    }
}