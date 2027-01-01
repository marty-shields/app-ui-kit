using Shields.UI.Components.Actions;

namespace Shields.UI.Tests.Components.Actions;

public class IconTests : ComponentTestBase
{
    [Test]
    public void Icon_IsHiddenFromScreenReaders()
    {
        var cut = Context.Render<Icon>(p => p.Add(x => x.Name, IconName.Chevron));

        Assert.Multiple(() =>
        {
            Assert.That(cut.Find("svg").GetAttribute("aria-hidden"), Is.EqualTo("true"));
            Assert.That(cut.Find("svg").GetAttribute("focusable"), Is.EqualTo("false"));
        });
    }

    [Test]
    public void EachIcon_DrawsItsOwnPath()
    {
        var paths = Enum.GetValues<IconName>()
            .Select(name => Context.Render<Icon>(p => p.Add(x => x.Name, name)).Find("path").GetAttribute("d"))
            .ToList();

        Assert.That(paths, Is.Unique.And.All.Not.Empty);
    }

    [Test]
    public void download_icon_renders_material_path()
    {
        var cut = Context.Render<Icon>(p => p.Add(x => x.Name, IconName.Download));

        Assert.That(cut.Find("path").GetAttribute("d"), Is.EqualTo("M480-320 280-520l56-56 104 104v-328h80v328l104-104 56 56-200 200Zm-240 160q-33 0-56.5-23.5T160-240v-120h80v120h480v-120h80v120q0 33-23.5 56.5T720-160H240Z"));
    }

    [Test]
    public void remove_done_icon_renders_material_path()
    {
        var cut = Context.Render<Icon>(p => p.Add(x => x.Name, IconName.RemoveDone));

        Assert.That(cut.Find("path").GetAttribute("d"), Is.EqualTo("M873-88 609-352 495-238 269-464l56-58 170 170 56-56-414-414 56-58 736 736-56 56ZM269-238 43-464l56-56 170 170 56 56-56 56Zm452-226-56-56 196-196 58 54-198 198ZM607-578l-56-56 86-86 56 56-86 86Z"));
    }

    [Test]
    public void Default_IsNeitherMutedNorSmall()
    {
        var cut = Context.Render<Icon>(p => p.Add(x => x.Name, IconName.Chevron));

        Assert.That(cut.Find("svg").ClassList, Is.EquivalentTo(new[] { "icon" }));
    }

    [TestCase(IconTone.Muted, "muted")]
    [TestCase(IconTone.Success, "success")]
    [TestCase(IconTone.Error, "error")]
    public void Tone_SetsClass(IconTone tone, string expected)
    {
        var cut = Context.Render<Icon>(p => p.Add(x => x.Name, IconName.Up).Add(x => x.Tone, tone));

        Assert.That(cut.Find("svg").ClassList, Is.EquivalentTo(new[] { "icon", expected }));
    }

    [Test]
    public void SmallSize_SetsClass()
    {
        var cut = Context.Render<Icon>(p => p.Add(x => x.Name, IconName.Chevron).Add(x => x.Size, IconSize.Small));

        Assert.That(cut.Find("svg").ClassList, Does.Contain("small"));
    }

    [Test]
    public void EveryIcon_RendersInEveryToneAndSize(
        [ValueSource(nameof(AllIcons))] IconName name,
        [Values] IconTone tone,
        [Values] IconSize size)
    {
        var cut = Context.Render<Icon>(p => p.Add(x => x.Name, name).Add(x => x.Tone, tone).Add(x => x.Size, size));

        var expected = new List<string> { "icon" };
        switch (tone)
        {
            case IconTone.Muted:
                expected.Add("muted");
                break;
            case IconTone.Success:
                expected.Add("success");
                break;
            case IconTone.Error:
                expected.Add("error");
                break;
        }

        if (size == IconSize.Small)
        {
            expected.Add("small");
        }

        Assert.Multiple(() =>
        {
            Assert.That(cut.Find("svg").ClassList, Is.EquivalentTo(expected));
            Assert.That(cut.Find("path").GetAttribute("d"), Is.Not.Empty);
        });
    }

    private static readonly IconName[] PlaybackIcons =
    [
        IconName.Play, IconName.Pause, IconName.SkipPrevious, IconName.SkipNext, IconName.Radio,
    ];

    [Test]
    public void PlaybackIcons_HaveNonEmptyPaths()
    {
        foreach (var name in PlaybackIcons)
        {
            var d = Context.Render<Icon>(p => p.Add(x => x.Name, name)).Find("path").GetAttribute("d");

            Assert.That(d, Is.Not.Empty);
        }
    }

    [Test]
    public void PlaybackIcons_RenderAtBothSizes()
    {
        foreach (var name in PlaybackIcons)
        {
            foreach (var size in Enum.GetValues<IconSize>())
            {
                var cut = Context.Render<Icon>(p => p.Add(x => x.Name, name).Add(x => x.Size, size));

                Assert.Multiple(() =>
                {
                    Assert.That(cut.Find("path").GetAttribute("d"), Is.Not.Empty);
                    Assert.That(cut.Find("svg").ClassList.Contains("small"), Is.EqualTo(size == IconSize.Small));
                });
            }
        }
    }

    [Test]
    public void PlaybackIcons_HaveUniquePaths()
    {
        var paths = PlaybackIcons
            .Select(name => Context.Render<Icon>(p => p.Add(x => x.Name, name)).Find("path").GetAttribute("d"));

        Assert.That(paths, Is.Unique);
    }

    // Every IconName either app used before the kit; Workout Log's Add is the kit's Plus.
    private static readonly string[] AppNames =
    [
        "Settings", "Back", "Close", "Delete", "Chevron", "Search", "Up", "Down", "Edit", "Check", "BarChart",
        "Record", "Note", "Calendar", "Add",
        "Today", "Scan", "Plus", "Minus", "ChevronLeft", "Star", "StarFilled",
    ];

    [Test]
    public void IconName_HasEveryNameEitherAppUses()
    {
        var expected = AppNames.Select(n => n == "Add" ? "Plus" : n).Distinct();

        Assert.That(Enum.GetNames<IconName>(), Is.SupersetOf(expected).And.No.Member("Add"));
    }

    [Test]
    public void EveryIcon_HasAGlyph([ValueSource(nameof(AllIcons))] IconName name)
    {
        var d = Context.Render<Icon>(p => p.Add(x => x.Name, name)).Find("path").GetAttribute("d");

        Assert.That(d, Does.StartWith("M").Or.StartWith("m"));
    }

    private static IEnumerable<IconName> AllIcons => Enum.GetValues<IconName>();
}
