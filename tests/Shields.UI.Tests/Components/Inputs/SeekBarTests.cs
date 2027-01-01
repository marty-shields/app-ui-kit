using System.Globalization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Shields.UI.Components.Inputs;

namespace Shields.UI.Tests.Components.Inputs;

public class SeekBarTests : ComponentTestBase
{
    private const string ModulePath = "./_content/Shields.UI/Components/Inputs/SeekBar.razor.js";

    // The track spans 200px at x=0, so a clientX is the position's share of the episode.
    private void Module(bool withBox = false)
    {
        var module = Context.JSInterop.SetupModule(ModulePath);
        module.SetupVoid("listen", _ => true);
        if (withBox)
        {
            module.Setup<double[]>("begin", _ => true).SetResult([0d, 200d]);
        }
    }

    [Test]
    public void renders_fill_share_and_time_labels()
    {
        Module();
        var cut = Context.Render<SeekBar>(p => p
            .Add(x => x.Value, TimeSpan.FromMinutes(30))
            .Add(x => x.Max, TimeSpan.FromHours(2))
            .Add(x => x.TestId, "seek"));

        Assert.Multiple(() =>
        {
            Assert.That(cut.Find(".rail").GetAttribute("style"), Does.Contain("--seek: 0.25"));
            Assert.That(cut.Find("[data-testid=seek-elapsed]").TextContent, Is.EqualTo("30:00"));
            Assert.That(cut.Find("[data-testid=seek-total]").TextContent, Is.EqualTo("2:00:00"));
        });
    }

    [Test]
    public void label_shows_the_hour_at_one_hour_and_drops_it_below()
    {
        Module();
        var below = Context.Render<SeekBar>(p => p
            .Add(x => x.Value, new TimeSpan(0, 59, 59))
            .Add(x => x.Max, new TimeSpan(1, 0, 0))
            .Add(x => x.TestId, "below"));
        var at = Context.Render<SeekBar>(p => p
            .Add(x => x.Value, new TimeSpan(1, 0, 0))
            .Add(x => x.Max, new TimeSpan(2, 0, 0))
            .Add(x => x.TestId, "at"));

        Assert.Multiple(() =>
        {
            Assert.That(below.Find("[data-testid=below-elapsed]").TextContent, Is.EqualTo("59:59"));
            Assert.That(below.Find("[data-testid=below-total]").TextContent, Is.EqualTo("1:00:00"));
            Assert.That(at.Find("[data-testid=at-elapsed]").TextContent, Is.EqualTo("1:00:00"));
        });
    }

    [Test]
    public void clamps_value_below_zero_and_above_max()
    {
        Module();
        var below = Context.Render<SeekBar>(p => p
            .Add(x => x.Value, TimeSpan.FromMinutes(-5))
            .Add(x => x.Max, TimeSpan.FromHours(2))
            .Add(x => x.TestId, "below"));
        var above = Context.Render<SeekBar>(p => p
            .Add(x => x.Value, TimeSpan.FromHours(3))
            .Add(x => x.Max, TimeSpan.FromHours(2))
            .Add(x => x.TestId, "above"));

        Assert.Multiple(() =>
        {
            Assert.That(below.Find(".rail").GetAttribute("style"), Does.Contain("--seek: 0"));
            Assert.That(below.Find("[data-testid=below-elapsed]").TextContent, Is.EqualTo("0:00"));
            Assert.That(above.Find(".rail").GetAttribute("style"), Does.Contain("--seek: 1"));
            Assert.That(above.Find("[data-testid=above-elapsed]").TextContent, Is.EqualTo("2:00:00"));
        });
    }

    [Test]
    public void tap_seeks_to_tapped_position()
    {
        var seeked = new List<TimeSpan>();
        Module(withBox: true);
        var cut = Context.Render<SeekBar>(p => p
            .Add(x => x.Value, TimeSpan.Zero)
            .Add(x => x.Max, TimeSpan.FromHours(2))
            .Add(x => x.TestId, "seek")
            .Add(x => x.OnSeek, EventCallback.Factory.Create<TimeSpan>(this, seeked.Add)));

        cut.Find("[data-testid=seek-track]").TriggerEvent("onpointerdown", new PointerEventArgs { ClientX = 50, PointerId = 1 });
        cut.WaitForAssertion(() => Assert.That(cut.Find("[data-testid=seek-bubble]").TextContent, Is.EqualTo("30:00")));
        cut.Find("[data-testid=seek-track]").TriggerEvent("onpointerup", new PointerEventArgs { ClientX = 50, PointerId = 1 });

        cut.WaitForAssertion(() => Assert.That(seeked, Is.EqualTo(new[] { TimeSpan.FromMinutes(30) })));
        Assert.That(cut.FindAll("[data-testid=seek-bubble]"), Is.Empty);
    }

    [Test]
    public void drag_previews_and_seeks_on_release()
    {
        var seeked = new List<TimeSpan>();
        Module(withBox: true);
        var cut = Context.Render<SeekBar>(p => p
            .Add(x => x.Value, TimeSpan.Zero)
            .Add(x => x.Max, TimeSpan.FromHours(2))
            .Add(x => x.TestId, "seek")
            .Add(x => x.OnSeek, EventCallback.Factory.Create<TimeSpan>(this, seeked.Add)));

        cut.Find("[data-testid=seek-track]").TriggerEvent("onpointerdown", new PointerEventArgs { ClientX = 50, PointerId = 1 });
        cut.WaitForAssertion(() => Assert.That(cut.Find("[data-testid=seek-bubble]").TextContent, Is.EqualTo("30:00")));

        cut.Find("[data-testid=seek-track]").TriggerEvent("onpointermove", new PointerEventArgs { ClientX = 150, PointerId = 1 });
        cut.WaitForAssertion(() => Assert.Multiple(() =>
        {
            Assert.That(cut.Find("[data-testid=seek-bubble]").TextContent, Is.EqualTo("1:30:00"));
            Assert.That(cut.Find(".track").ClassList, Does.Contain("dragging"));
            Assert.That(seeked, Is.Empty, "the drag previews; OnSeek waits for the release");
        }));

        cut.Find("[data-testid=seek-track]").TriggerEvent("onpointerup", new PointerEventArgs { ClientX = 150, PointerId = 1 });
        cut.WaitForAssertion(() => Assert.That(seeked, Is.EqualTo(new[] { TimeSpan.FromMinutes(90) })));

        Assert.Multiple(() =>
        {
            Assert.That(cut.FindAll("[data-testid=seek-bubble]"), Is.Empty);
            Assert.That(cut.Find(".track").ClassList, Does.Not.Contain("dragging"));
        });
    }

    [Test]
    public void drag_clamps_beyond_the_track_ends()
    {
        var seeked = new List<TimeSpan>();
        Module(withBox: true);
        var cut = Context.Render<SeekBar>(p => p
            .Add(x => x.Value, TimeSpan.FromMinutes(30))
            .Add(x => x.Max, TimeSpan.FromHours(2))
            .Add(x => x.TestId, "seek")
            .Add(x => x.OnSeek, EventCallback.Factory.Create<TimeSpan>(this, seeked.Add)));

        // The track spans x=0 to x=200; a release past either end clamps to the nearest episode end.
        cut.Find("[data-testid=seek-track]").TriggerEvent("onpointerdown", new PointerEventArgs { ClientX = 100, PointerId = 1 });
        cut.Find("[data-testid=seek-track]").TriggerEvent("onpointermove", new PointerEventArgs { ClientX = 500, PointerId = 1 });
        cut.WaitForAssertion(() => Assert.That(cut.Find("[data-testid=seek-bubble]").TextContent, Is.EqualTo("2:00:00")));
        cut.Find("[data-testid=seek-track]").TriggerEvent("onpointerup", new PointerEventArgs { ClientX = 500, PointerId = 1 });

        cut.Find("[data-testid=seek-track]").TriggerEvent("onpointerdown", new PointerEventArgs { ClientX = 100, PointerId = 2 });
        cut.Find("[data-testid=seek-track]").TriggerEvent("onpointermove", new PointerEventArgs { ClientX = -50, PointerId = 2 });
        cut.Find("[data-testid=seek-track]").TriggerEvent("onpointerup", new PointerEventArgs { ClientX = -50, PointerId = 2 });

        cut.WaitForAssertion(() => Assert.That(seeked, Is.EqualTo(new[] { TimeSpan.FromHours(2), TimeSpan.Zero })));
    }

    [Test]
    public void arrow_keys_step_and_home_end_jump()
    {
        var seeked = new List<TimeSpan>();
        Module();
        var cut = Context.Render<SeekBar>(p => p
            .Add(x => x.Value, TimeSpan.FromMinutes(30))
            .Add(x => x.Max, TimeSpan.FromHours(2))
            .Add(x => x.TestId, "seek")
            .Add(x => x.OnSeek, EventCallback.Factory.Create<TimeSpan>(this, seeked.Add)));

        // The bar is controlled: every key steps from Value, which only the parent moves.
        cut.Find("[data-testid=seek-track]").KeyDown(new KeyboardEventArgs { Key = "ArrowRight" });
        cut.Find("[data-testid=seek-track]").KeyDown(new KeyboardEventArgs { Key = "ArrowLeft" });
        cut.Find("[data-testid=seek-track]").KeyDown(new KeyboardEventArgs { Key = "Home" });
        cut.Find("[data-testid=seek-track]").KeyDown(new KeyboardEventArgs { Key = "End" });
        cut.Find("[data-testid=seek-track]").KeyDown(new KeyboardEventArgs { Key = "a" });

        cut.WaitForAssertion(() => Assert.That(seeked, Is.EqualTo(new[]
        {
            TimeSpan.FromSeconds(30 * 60 + 10),
            TimeSpan.FromSeconds(30 * 60 - 10),
            TimeSpan.Zero,
            TimeSpan.FromHours(2),
        })));
    }

    [Test]
    public void exposes_slider_roles_and_values()
    {
        Module();
        var cut = Context.Render<SeekBar>(p => p
            .Add(x => x.Value, new TimeSpan(0, 24, 38))
            .Add(x => x.Max, new TimeSpan(1, 52, 0))
            .Add(x => x.AriaLabel, "Episode position"));

        var track = cut.Find(".track");

        Assert.Multiple(() =>
        {
            Assert.That(track.GetAttribute("role"), Is.EqualTo("slider"));
            Assert.That(track.GetAttribute("tabindex"), Is.EqualTo("0"));
            Assert.That(track.GetAttribute("aria-label"), Is.EqualTo("Episode position"));
            Assert.That(track.GetAttribute("aria-valuemin"), Is.EqualTo("0"));
            Assert.That(track.GetAttribute("aria-valuemax"), Is.EqualTo("6720"));
            Assert.That(track.GetAttribute("aria-valuenow"), Is.EqualTo("1478"));
            Assert.That(track.GetAttribute("aria-valuetext"), Is.EqualTo("24:38"));
        });
    }

    [Test]
    public void step_defaults_to_ten_seconds()
    {
        Module();
        var seeked = new List<TimeSpan>();
        var cut = Context.Render<SeekBar>(p => p
            .Add(x => x.Value, TimeSpan.Zero)
            .Add(x => x.Max, TimeSpan.FromHours(1))
            .Add(x => x.OnSeek, EventCallback.Factory.Create<TimeSpan>(this, seeked.Add)));

        cut.Find(".track").KeyDown(new KeyboardEventArgs { Key = "ArrowRight" });
        cut.WaitForAssertion(() => Assert.That(seeked, Is.EqualTo(new[] { TimeSpan.FromSeconds(10) })));

        var custom = new List<TimeSpan>();
        var stepped = Context.Render<SeekBar>(p => p
            .Add(x => x.Value, TimeSpan.FromMinutes(30))
            .Add(x => x.Max, TimeSpan.FromHours(1))
            .Add(x => x.Step, TimeSpan.FromSeconds(30))
            .Add(x => x.OnSeek, EventCallback.Factory.Create<TimeSpan>(this, custom.Add)));

        // Steps from a non-zero value, so a hardcoded 10s default would give 30:10 instead.
        stepped.Find(".track").KeyDown(new KeyboardEventArgs { Key = "ArrowRight" });
        stepped.WaitForAssertion(() => Assert.That(custom, Is.EqualTo(new[] { TimeSpan.FromSeconds(30 * 60 + 30) })));
    }

    [Test]
    public void renders_labels_in_the_invariant_culture()
    {
        var saved = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");
            Module();
            var cut = Context.Render<SeekBar>(p => p
                .Add(x => x.Value, new TimeSpan(1, 52, 0))
                .Add(x => x.Max, new TimeSpan(1, 52, 0))
                .Add(x => x.TestId, "seek"));

            Assert.Multiple(() =>
            {
                Assert.That(cut.Find("[data-testid=seek-elapsed]").TextContent, Is.EqualTo("1:52:00"));
                Assert.That(cut.Find("[data-testid=seek-total]").TextContent, Is.EqualTo("1:52:00"));
                Assert.That(cut.Find(".track").GetAttribute("aria-valuetext"), Is.EqualTo("1:52:00"));
            });
        }
        finally
        {
            CultureInfo.CurrentCulture = saved;
        }
    }

    [Test]
    public void max_of_zero_renders_empty_and_never_seeks()
    {
        var seeked = new List<TimeSpan>();
        Module(withBox: true);
        var cut = Context.Render<SeekBar>(p => p
            .Add(x => x.Value, TimeSpan.FromMinutes(30))
            .Add(x => x.Max, TimeSpan.Zero)
            .Add(x => x.TestId, "seek")
            .Add(x => x.OnSeek, EventCallback.Factory.Create<TimeSpan>(this, seeked.Add)));

        Assert.Multiple(() =>
        {
            Assert.That(cut.Find(".rail").GetAttribute("style"), Does.Contain("--seek: 0"));
            Assert.That(cut.Find("[data-testid=seek-elapsed]").TextContent, Is.EqualTo("0:00"));
            Assert.That(cut.Find("[data-testid=seek-total]").TextContent, Is.EqualTo("0:00"));
        });

        cut.Find("[data-testid=seek-track]").KeyDown(new KeyboardEventArgs { Key = "ArrowRight" });
        cut.Find("[data-testid=seek-track]").KeyDown(new KeyboardEventArgs { Key = "End" });
        cut.Find("[data-testid=seek-track]").TriggerEvent("onpointerdown", new PointerEventArgs { ClientX = 100, PointerId = 1 });
        cut.Find("[data-testid=seek-track]").TriggerEvent("onpointermove", new PointerEventArgs { ClientX = 150, PointerId = 1 });
        cut.Find("[data-testid=seek-track]").TriggerEvent("onpointerup", new PointerEventArgs { ClientX = 150, PointerId = 1 });

        Assert.Multiple(() =>
        {
            Assert.That(seeked, Is.Empty, "no episode, so no seek");
            Assert.That(cut.FindAll("[data-testid=seek-bubble]"), Is.Empty);
        });
    }

    [Test]
    public void test_id_and_aria_label_render()
    {
        Module();
        var cut = Context.Render<SeekBar>(p => p
            .Add(x => x.Value, TimeSpan.FromMinutes(30))
            .Add(x => x.Max, TimeSpan.FromHours(2))
            .Add(x => x.TestId, "seek")
            .Add(x => x.AriaLabel, "Episode position"));
        var plain = Context.Render<SeekBar>(p => p
            .Add(x => x.Value, TimeSpan.FromMinutes(30))
            .Add(x => x.Max, TimeSpan.FromHours(2)));

        Assert.Multiple(() =>
        {
            Assert.That(cut.Find(".seek").GetAttribute("data-testid"), Is.EqualTo("seek"));
            Assert.That(cut.Find("[data-testid=seek-track]").GetAttribute("aria-label"), Is.EqualTo("Episode position"));
            Assert.That(plain.Find(".seek").GetAttribute("data-testid"), Is.Null);
            Assert.That(plain.Find(".track").GetAttribute("data-testid"), Is.Null);
        });
    }
}
