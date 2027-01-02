using System.Text.RegularExpressions;

namespace Shields.UI.Tests.DesignSystem;

public partial class ZIndexTokenTests
{
    // The layer bands in the order tokens.css declares them, each lifting the band above it: content, raised content,
    // the bars, the status slot, then the overlays. A status message sits above every screen band and under every overlay.
    private static readonly (string Token, int Value)[] Layers =
    [
        ("--z-content", 1),
        ("--z-content-raised", 2),
        ("--z-bar", 3),
        ("--z-status", 4),
        ("--z-sheet", 10),
        ("--z-sheet-raised", 11),
        ("--z-dialog", 20),
    ];

    [Test]
    public void LayerTokens_ExistInOrder()
    {
        var tokens = Layers.Select(l => l.Token);
        var declared = DesignTokens.TokensCssNames.Where(n => tokens.Contains(n)).ToList();

        Assert.That(declared, Is.EqualTo(tokens), "tokens.css declares every layer token, in the order of the bands");
        Assert.Multiple(() =>
        {
            foreach (var (token, value) in Layers)
            {
                Assert.That(DesignTokens.Value(token), Is.EqualTo(value.ToString()), token);
            }
        });
    }

    [Test]
    public void NoZIndexLiteralsRemain_InShippedComponentCss()
    {
        var literals = RepoFiles.Find("*.razor.css", "src", "Shields.UI")
            .Select(file => (File: Path.GetRelativePath(RepoFiles.Root, file), Hits: LiteralZIndex().Matches(File.ReadAllText(file))))
            .Where(f => f.Hits.Count > 0)
            .ToList();

        Assert.That(literals.Select(f => $"{f.File}: {string.Join(" and ", f.Hits.Select(h => h.Value.Trim()))}"), Is.Empty,
            "every z-index in a component is a layer token, so no rule can drift out of the bands");
    }

    [Test]
    public void StatusSlot_IsAboveContentAndBars()
    {
        var declarations = CssRules.Declarations("AppScreen", ".status-slot");

        Assert.Multiple(() =>
        {
            Assert.That(declarations["position"], Is.EqualTo("absolute"), "z-index only applies to a positioned element");
            Assert.That(declarations["z-index"], Is.EqualTo("var(--z-status)"));
        });
    }

    [TestCase("Lists", "ListRow", ".swipeable > .row", "--z-content")]
    [TestCase("Lists", "ListRow", ".actions", "--z-content-raised")]
    [TestCase("Lists", "SectionHeader", ".sticky", "--z-content")]
    [TestCase("Layout", "AppScreen", ".top-bar", "--z-bar")]
    [TestCase("Layout", "AppScreen", ".toolbar", "--z-bar")]
    [TestCase("Layout", "AppScreen", ".pull-refresh", "--z-content-raised")]
    [TestCase("Overlays", "Sheet", ".scrim", "--z-sheet")]
    [TestCase("Overlays", "Sheet", ".sheet", "--z-sheet-raised")]
    [TestCase("Overlays", "ConfirmDialog", ".scrim", "--z-dialog")]
    public void ReplacedRules_ReferenceTheLayerToken(string group, string component, string selector, string token) =>
        Assert.That(CssRules.Declarations(group, component, selector)["z-index"], Is.EqualTo($"var({token})"));

    [GeneratedRegex(@"z-index\s*:\s*[-+]?\d[\d.]*")]
    private static partial Regex LiteralZIndex();
}
