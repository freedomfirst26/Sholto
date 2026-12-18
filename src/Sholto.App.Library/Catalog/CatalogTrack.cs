namespace Sholto.App.Library.Catalog;

/// <summary>One row of the persistent track catalog: the catalog id and what the scanner last read for the file.</summary>
public sealed record CatalogTrack(Guid Id, Track Track);
