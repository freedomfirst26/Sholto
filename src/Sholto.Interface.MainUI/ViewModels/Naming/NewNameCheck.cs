namespace Sholto.Interface.MainUI.ViewModels.Naming;

/// <summary>The verdict on a typed name: the cleaned name when it is usable, else what is wrong with it.</summary>
public sealed record NewNameCheck(string? Name, NewNameProblem Problem);
