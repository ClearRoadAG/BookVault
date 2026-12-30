using BookVault.Domain;

public class WorkspaceTests
{
    [Fact]
    public void StartsWithoutCompany()
    {
        Assert.False(new Workspace().HasCompany);
        Assert.Throws<ArgumentException>(() => new Workspace(" "));
    }
}
