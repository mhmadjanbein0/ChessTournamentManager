namespace ChessTournamentManager.WPF.Services;

/// <summary>
/// Message boxes and file dialogs used by the view models.
/// The view models talk to this interface instead of calling MessageBox directly,
/// which keeps them independent of concrete windows.
/// </summary>
public interface IDialogService
{
    /// <summary>Asks a Yes/No question. Returns true for Yes.</summary>
    bool Confirm(string message, string title);

    void ShowError(string message, string title = "Error");

    void ShowInfo(string message, string title);

    /// <summary>Asks where to export a JSON file. Returns null when cancelled.</summary>
    string? AskSaveJsonPath(string suggestedFileName);

    /// <summary>Asks which JSON file to import. Returns null when cancelled.</summary>
    string? AskOpenJsonPath();
}
