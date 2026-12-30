using BookVault.Domain;

public class ReferenceAmountTests
{
    [Fact]
    public void ExactOrRejected()
    {
        Assert.Equal(0.00000001m, ReferenceAmount.Parse("0.00000001"));
        Assert.Equal(long.MaxValue,Money.Encode(ReferenceAmount.Parse("92233720368547758.07"),2));
        foreach (var bad in new[]{"1,00","-1","1.00000000000000000000000000000000001","1e3",""})
            Assert.Throws<ArgumentException>(()=>ReferenceAmount.Parse(bad));
    }
}
