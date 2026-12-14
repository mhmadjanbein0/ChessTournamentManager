using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace ChessTournamentManager.WPF.ViewModels;

/// <summary>
/// Base class of all view models. Implements <see cref="INotifyPropertyChanged"/> so that
/// WPF bindings update the screen automatically when a property changes.
/// </summary>
public abstract class ViewModelBase : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    /// <summary>
    /// Sets a backing field and raises PropertyChanged only if the value really changed.
    /// Returns true when the value changed.
    /// </summary>
    protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return false;
        }

        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }
}
