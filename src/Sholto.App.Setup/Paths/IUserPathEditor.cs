namespace Sholto.App.Setup.Paths;

/// <summary>Puts a folder on the Windows User PATH.</summary>
public interface IUserPathEditor
{
    /// <summary>Adds <paramref name="folder"/> to the User PATH once (and to this process's PATH, so programs started
    /// from here find it). True when it is on it afterwards; false when the PATH could not be read or written.</summary>
    bool Add(string folder);
}
