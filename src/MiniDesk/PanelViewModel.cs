using System;
using System.ComponentModel;
using System.Windows.Input;

namespace MiniDesk;

public sealed class PanelViewModel : INotifyPropertyChanged
{
    private readonly MainService main;
    public PanelConfig Panel { get; }
    public string Name => Panel.Name;
    public ICommand AddCommand { get; }
    public ICommand CreateCommand { get; }
    public ICommand SettingsCommand { get; }
    public ICommand HideCommand { get; }
    public ICommand ExitCommand { get; }
    public ICommand OpenCommand { get; }
    public ICommand RenameCommand { get; }
    public ICommand ChangeIconCommand { get; }
    public ICommand RemoveCommand { get; }
    public event PropertyChangedEventHandler? PropertyChanged;

    public PanelViewModel(MainService main, PanelConfig panel)
    {
        this.main = main;
        Panel = panel;
        AddCommand = new Command(_ => main.Shortcuts.Add(Panel));
        CreateCommand = new Command(_ => main.Create());
        SettingsCommand = new Command(_ => main.Settings(Panel));
        HideCommand = new Command(_ => main.SetVisible(Panel, false));
        ExitCommand = new Command(_ => main.Exit());
        OpenCommand = new Command(p => { if (p is Shortcut item) main.Shortcuts.Open(item); });
        RenameCommand = new Command(p => { if (p is Shortcut item) main.Shortcuts.Rename(Panel, item); });
        ChangeIconCommand = new Command(p => { if (p is Shortcut item) main.Shortcuts.ChangeIcon(Panel, item); });
        RemoveCommand = new Command(p => { if (p is Shortcut item) main.Shortcuts.Remove(Panel, item); });
    }
    public void NotifyChanges() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Name)));

    private sealed class Command : ICommand
    {
        private readonly Action<object?> execute;
        public Command(Action<object?> execute) { this.execute = execute; }
        public bool CanExecute(object? parameter) => true;
        public void Execute(object? parameter) => execute(parameter);
        public event EventHandler? CanExecuteChanged { add { } remove { } }
    }
}
