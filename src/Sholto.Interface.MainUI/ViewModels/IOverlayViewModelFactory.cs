namespace Sholto.Interface.MainUI.ViewModels;

/// <summary>Builds the overlay view models that only exist once the database is attached.</summary>
public interface IOverlayViewModelFactory
{
    TagEditorViewModel TagEditor();
    CratePickerViewModel CratePicker();

    /// <summary>The inline name field for a new crate or tag.</summary>
    Naming.INewNameEntry NewName();
}
