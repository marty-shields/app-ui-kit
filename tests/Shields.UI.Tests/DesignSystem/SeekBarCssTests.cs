namespace Shields.UI.Tests.DesignSystem;

public class SeekBarCssTests
{
    private static readonly string Css = RepoFiles.Read("src", "Shields.UI", "Components", "Inputs", "SeekBar.razor.css");

    private static IReadOnlyList<string> Declarations(string selector) => TouchTargetCheck.Declarations(Css, selector);

    // The thin bar is easy to miss; the track around it carries the touch target, with the rail centred in it.
    [Test]
    public void Track_IsATouchTargetWithTheRailCentred()
    {
        var declarations = Declarations(".track");

        Assert.Multiple(() =>
        {
            Assert.That(declarations, Has.Member("display: flex"));
            Assert.That(declarations, Has.Member("align-items: center"));
            Assert.That(declarations, Has.Member("min-height: var(--touch-target)"));
        });
    }

    // The rail, the fill and the knob all position from the one --seek share, so they cannot drift apart.
    [Test]
    public void RailFillAndKnob_PositionFromTheSameSeekShare()
    {
        Assert.Multiple(() =>
        {
            Assert.That(Declarations(".rail"), Has.Member("--seek: 0"));
            Assert.That(Declarations(".fill"), Has.Member("width: calc(var(--seek) * 100%)"));
            Assert.That(Declarations(".knob"), Has.Member("left: calc(var(--seek) * 100%)"));
        });
    }

    // The knob grows on hover and drag but keeps its centre on the rail: its size and margins come from --knob.
    [Test]
    public void Knob_GrowsWithoutLeavingTheRail()
    {
        var declarations = Declarations(".knob");

        Assert.Multiple(() =>
        {
            Assert.That(declarations, Has.Member("--knob: var(--seek-bar-knob)"));
            Assert.That(declarations, Has.Member("margin-top: calc((var(--seek-bar-height) - var(--knob)) / 2)"));
            Assert.That(declarations, Has.Member("margin-left: calc(-0.5 * var(--knob))"));
            Assert.That(Declarations(".track.dragging .knob"), Has.Member("--knob: calc(var(--seek-bar-knob) * 1.5)"));
        });
    }
}
