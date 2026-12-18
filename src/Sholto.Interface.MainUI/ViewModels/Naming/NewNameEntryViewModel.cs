using System.ComponentModel;
using System.Runtime.CompilerServices;
using Sholto.Data;

namespace Sholto.Interface.MainUI.ViewModels.Naming;

/// <inheritdoc cref="INewNameEntry"/>
public sealed class NewNameEntryViewModel(IQueryAsker asker, ICommandSender sender, IAppThread appThread,
    ITagRecency recency, INewNameValidator validator) : INewNameEntry
{
    private const int TagLookupLimit = 50;

    private readonly IQueryAsker _asker = asker;
    private readonly ICommandSender _sender = sender;
    private readonly IAppThread _appThread = appThread;
    private readonly ITagRecency _recency = recency;
    private readonly INewNameValidator _validator = validator;

    private Guid? _trackId;
    private string _text = "";

    public event PropertyChangedEventHandler? PropertyChanged;

    public event Action? Created;

    public bool IsOpen { get; private set; }

    public NewNameKind Kind { get; private set; }

    public string Heading => Kind == NewNameKind.Crate ? "NEW CRATE" : "NEW TAG";

    public string Watermark => Kind == NewNameKind.Crate ? "Crate name…" : "Tag name…";

    public string Text
    {
        get => _text;
        set
        {
            if (_text == value) return;
            _text = value;
            Notify();
            SetError(null);
        }
    }

    public string? Error { get; private set; }

    public void Begin(NewNameKind kind, Guid? trackId = null)
    {
        Kind = kind;
        _trackId = trackId;
        _text = "";
        Error = null;
        IsOpen = true;
        Notify(nameof(Kind));
        Notify(nameof(Heading));
        Notify(nameof(Watermark));
        Notify(nameof(Text));
        Notify(nameof(Error));
        Notify(nameof(IsOpen));
    }

    public void Cancel()
    {
        if (!IsOpen) return;
        IsOpen = false;
        Notify(nameof(IsOpen));
    }

    public void Confirm() => _ = ConfirmAsync();

    public async Task ConfirmAsync()
    {
        try
        {
            if (!IsOpen) return;
            var kind = Kind;
            var raw = _text;
            var taken = await ExistingNamesAsync(kind, raw);
            _appThread.Post(() => Apply(kind, raw, taken));
        }
        catch (Exception ex)
        {
            // Fired and forgotten from Confirm(): show the failure in the field rather than drop it.
            _appThread.Post(() => SetError(ex.Message));
        }
    }

    private void Apply(NewNameKind kind, string raw, IReadOnlyList<string> taken)
    {
        // The field was cancelled or reopened for something else while the answer was on its way.
        if (!IsOpen || kind != Kind || raw != _text) return;
        var check = _validator.Check(raw, taken);
        if (check.Name is not { } name)
        {
            SetError(Message(kind, check.Problem, raw));
            return;
        }
        var origin = new Origin(InterfaceIds.MainUI, "new-name", "confirm");
        var track = _trackId ?? Guid.Empty;
        if (kind == NewNameKind.Crate) _sender.Send(new CreateCrate(name, track, origin));
        else
        {
            _sender.Send(new CreateTag(name, track, origin));
            // A new tag leads the rail until something newer is picked.
            _recency.MarkUsed(name);
        }
        IsOpen = false;
        Notify(nameof(IsOpen));
        Created?.Invoke();
    }

    private async Task<IReadOnlyList<string>> ExistingNamesAsync(NewNameKind kind, string raw)
    {
        var typed = raw.Trim();
        if (typed.Length == 0) return [];
        if (kind == NewNameKind.Crate)
        {
            var crates = await _asker.AskAsync<SearchCrates, IReadOnlyList<CrateRef>>(new SearchCrates("")) ?? [];
            return [.. crates.Select(c => c.Name)];
        }
        var tags = await _asker.AskAsync<SearchTags, IReadOnlyList<TagHit>>(new SearchTags(typed, TagLookupLimit)) ?? [];
        return [.. tags.Select(t => t.Name)];
    }

    private string Message(NewNameKind kind, NewNameProblem problem, string raw)
    {
        var what = kind == NewNameKind.Crate ? "crate" : "tag";
        return problem switch
        {
            NewNameProblem.Empty => $"Type a name for the {what}",
            NewNameProblem.TooLong => $"At most {_validator.MaxLength} characters",
            NewNameProblem.Duplicate => $"A {what} called “{raw.Trim()}” already exists",
            _ => "",
        };
    }

    private void SetError(string? error)
    {
        if (Error == error) return;
        Error = error;
        Notify(nameof(Error));
    }

    private void Notify([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
