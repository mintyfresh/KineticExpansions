using KineticExpansions.Chirurgeon;

namespace KineticExpansions.Tests;

public class BurnLabelTests
{
    [Fact]
    public void WithoutBuffer_MatchesGameText()
    {
        Assert.Equal("<size=120%><b>3</b></size>/7", BurnLabel.Format(3, 7, null));
    }

    [Fact]
    public void WithBuffer_AppendsRemainingPool()
    {
        Assert.Equal("<size=120%><b>3</b></size>/7 <color=#7EC8E3>+2</color>", BurnLabel.Format(3, 7, 2));
    }

    [Fact]
    public void EmptyBuffer_StillShown()
    {
        Assert.Equal("<size=120%><b>0</b></size>/5 <color=#7EC8E3>+0</color>", BurnLabel.Format(0, 5, 0));
    }
}
