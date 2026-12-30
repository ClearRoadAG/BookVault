namespace BookVault.Application;

public enum Theme { Light, Dark }
public enum StartPage { Dashboard, Settings }

public sealed record Preferences(Theme Theme = Theme.Light, StartPage StartPage = StartPage.Dashboard);

public interface IPreferenceStore
{
    Preferences Load();
    void Save(Preferences preferences);
}

public sealed class PreferenceService(IPreferenceStore store)
{
    public Preferences Current { get; private set; } = store.Load();

    public void Update(Preferences next)
    {
        if (!Enum.IsDefined(next.Theme) || !Enum.IsDefined(next.StartPage))
            throw new ArgumentException("Unsupported preference.");
        store.Save(next);
        Current = next;
    }
}
