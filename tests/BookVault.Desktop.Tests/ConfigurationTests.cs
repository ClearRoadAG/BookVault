using BookVault.Application;
using BookVault.Infrastructure;
using System.IO;

public class ConfigurationTests
{
    [Fact]
    public void RoundTripAndRecover()
    {
        var folder = Directory.CreateTempSubdirectory();
        try
        {
            var store = new JsonPreferenceStore(folder.FullName);
            Assert.Equal(new Preferences(), store.Load());
            var expected = new Preferences(Theme.Dark, StartPage.Settings);
            store.Save(expected);
            Assert.Equal(expected, new JsonPreferenceStore(folder.FullName).Load());
            File.WriteAllText(Path.Combine(folder.FullName, "preferences.json"), "{");
            Assert.Equal(new Preferences(), store.Load());
        }
        finally { folder.Delete(true); }
    }
}
