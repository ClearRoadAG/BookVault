using BookVault.Application;

public class PreferenceTests : IPreferenceStore
{
    Preferences IPreferenceStore.Load() => new();
    void IPreferenceStore.Save(Preferences preferences) => throw new IOException();

    [Fact]
    public void FailedWriteKeepsPreviousState()
    {
        var service = new PreferenceService(this);
        Assert.Throws<IOException>(() => service.Update(new(Theme.Dark)));
        Assert.Equal(Theme.Light, service.Current.Theme);
    }
}
