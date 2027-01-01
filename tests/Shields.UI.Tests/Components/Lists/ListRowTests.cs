using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using Shields.UI.Components.Actions;
using Shields.UI.Components.Lists;
using Shields.UI.Logging;

namespace Shields.UI.Tests.Components.Lists;

public class ListRowTests : ComponentTestBase
{
    [Test]
    public void WithOnClick_RendersButtonThatRaisesIt()
    {
        var clicked = false;
        var cut = Context.Render<ListRow>(p => p
            .Add(x => x.Text, "Workouts")
            .Add(x => x.OnClick, () => clicked = true));

        cut.Find("button").Click();

        Assert.That(clicked, Is.True);
    }

    [Test]
    public void WithOnClick_EndsInAMutedChevron()
    {
        var cut = Context.Render<ListRow>(p => p
            .Add(x => x.Text, "Workouts")
            .Add(x => x.OnClick, () => { }));

        var chevron = cut.FindComponent<Icon>().Instance;

        Assert.That((chevron.Name, chevron.Tone, chevron.Size), Is.EqualTo((IconName.Chevron, IconTone.Muted, IconSize.Default)));
    }

    [Test]
    public void Aside_IsBeforeTheChevron()
    {
        var cut = Context.Render<ListRow>(p => p
            .Add(x => x.Text, "Dumbbell Curl")
            .Add(x => x.Aside, "Strength")
            .Add(x => x.OnClick, () => { }));

        Assert.Multiple(() =>
        {
            Assert.That(cut.Find("button").Children.TakeLast(2).Select(c => c.ClassName), Is.EqualTo(new[] { "aside", "chevron" }));
            Assert.That(cut.Find(".aside").TextContent, Is.EqualTo("Strength"));
        });
    }

    [Test]
    public void Aside_WithoutOnClick_IsAtTheEnd()
    {
        var cut = Context.Render<ListRow>(p => p.Add(x => x.Text, "Plank").Add(x => x.Aside, "Strength"));

        Assert.That(cut.Find("div.row").LastElementChild!.ClassName, Is.EqualTo("aside"));
    }

    [Test]
    public void WithoutOnClick_HasNoChevron() =>
        Assert.That(Context.Render<ListRow>(p => p.Add(x => x.Text, "Porridge oats")).FindAll(".chevron"), Is.Empty);

    [Test]
    public void TestId_IsOnTheRow_TappableOrNot()
    {
        var tappable = Context.Render<ListRow>(p => p.Add(x => x.Text, "A").Add(x => x.OnClick, () => { }).Add(x => x.TestId, "row"));
        var plain = Context.Render<ListRow>(p => p.Add(x => x.Text, "A").Add(x => x.TestId, "row"));

        Assert.Multiple(() =>
        {
            Assert.That(tappable.Find("[data-testid=row]").TagName, Is.EqualTo("BUTTON"));
            Assert.That(plain.Find("[data-testid=row]").TagName, Is.EqualTo("DIV"));
        });
    }

    [Test]
    public void NoAside_RendersNone() =>
        Assert.That(Context.Render<ListRow>(p => p.Add(x => x.Text, "Workouts")).FindAll(".aside"), Is.Empty);

    [Test]
    public void WithoutOnClick_RendersStaticRow()
    {
        var cut = Context.Render<ListRow>(p => p.Add(x => x.Text, "Tue 20 Oct 2026 · 18:05"));

        Assert.Multiple(() =>
        {
            Assert.That(cut.FindAll("button"), Is.Empty);
            Assert.That(cut.Find(".text").TextContent, Is.EqualTo("Tue 20 Oct 2026 · 18:05"));
        });
    }

    [Test]
    public void WithoutDetail_HasOneLine()
    {
        var cut = Context.Render<ListRow>(p => p.Add(x => x.Text, "Workouts").Add(x => x.OnClick, () => { }));

        Assert.Multiple(() =>
        {
            Assert.That(cut.FindAll(".detail"), Is.Empty);
            Assert.That(cut.Find(".row").ClassList, Does.Not.Contain("two-line"));
        });
    }

    [TestCase(true)]
    [TestCase(false)]
    public void Detail_ShowsUnderTheText(bool tappable)
    {
        var cut = Context.Render<ListRow>(p =>
        {
            p.Add(x => x.Text, "Barbell Back Squat").Add(x => x.Detail, "Last Tue 20 Oct · 70kg × 3");
            if (tappable)
            {
                p.Add(x => x.OnClick, () => { });
            }
        });

        Assert.Multiple(() =>
        {
            Assert.That(cut.FindAll(".texts > span").Select(s => s.TextContent), Is.EqualTo(new[] { "Barbell Back Squat", "Last Tue 20 Oct · 70kg × 3" }));
            Assert.That(cut.Find(".row").ClassList, Does.Contain("two-line"));
        });
    }

    [Test]
    public void TextAndDetail_AreMarkedWrapOk_InBothVariants()
    {
        foreach (var clickable in new[] { true, false })
        {
            var cut = Context.Render<ListRow>(p =>
            {
                p.Add(x => x.Text, "Barbell Back Squat").Add(x => x.Detail, "Last Tue");
                if (clickable)
                {
                    p.Add(x => x.OnClick, () => { });
                }
            });

            Assert.That(cut.FindAll(".text[data-wrap-ok], .detail[data-wrap-ok]"), Has.Count.EqualTo(2), $"clickable: {clickable}");
        }
    }

    [Test]
    public void Css_WrapsTextAndDetail_AndKeepsAsideAndChevronWhole()
    {
        var css = RepoFiles.Read("src", "Shields.UI", "Components", "Lists", "ListRow.razor.css");

        Assert.Multiple(() =>
        {
            foreach (var selector in new[] { ".text", ".detail" })
            {
                Assert.That(Rule(css, selector), Does.Contain("overflow-wrap: anywhere;"), selector);
                Assert.That(Rule(css, selector), Does.Not.Contain("text-overflow"), selector);
                Assert.That(Rule(css, selector), Does.Not.Contain("white-space: nowrap;"), selector);
            }

            Assert.That(Rule(css, ".aside"), Does.Contain("flex-shrink: 0;"));
            Assert.That(Rule(css, ".aside"), Does.Contain("white-space: nowrap;"));
            Assert.That(Rule(css, ".chevron"), Does.Contain("flex-shrink: 0;"));
        });
    }

    private static string Rule(string css, string selector) =>
        System.Text.RegularExpressions.Regex.Match(css, System.Text.RegularExpressions.Regex.Escape(selector) + @"\s*\{(?<rule>[^}]*)\}").Groups["rule"].Value;

    [Test]
    public void Divider_IsOnByDefault_AndFalseDropsIt()
    {
        var plain = Context.Render<ListRow>(p => p.Add(x => x.Text, "A"));
        var without = Context.Render<ListRow>(p => p.Add(x => x.Text, "A").Add(x => x.Divider, false));

        Assert.Multiple(() =>
        {
            Assert.That(plain.Find(".row").ClassList, Does.Not.Contain("no-divider"));
            Assert.That(without.Find(".row").ClassList, Does.Contain("no-divider"));
        });
    }

    [Test]
    public void DividerFalse_AlsoDropsItOnATappableRow()
    {
        var cut = Context.Render<ListRow>(p => p.Add(x => x.Text, "A").Add(x => x.Divider, false).Add(x => x.OnClick, () => { }));

        Assert.That(cut.Find("button").ClassList, Does.Contain("no-divider"));
    }

    [Test]
    public void Css_Headline_GivesEveryPartItsOwnGridCell()
    {
        var css = RepoFiles.Read("src", "Shields.UI", "Components", "Lists", "ListRow.razor.css");

        Assert.Multiple(() =>
        {
            Assert.That(css, Does.Contain("grid-template-columns: auto minmax(0, 1fr) auto auto auto auto;"));
            Assert.That(css, Does.Contain(".headline .leading {\n    grid-column: 1;"));
            Assert.That(css, Does.Contain(".headline .text {\n    grid-column: 2;"));
            Assert.That(css, Does.Contain(".headline .aside {\n    grid-column: 3;"));
            Assert.That(css, Does.Contain(".headline .change {\n    grid-column: 4;"));
            Assert.That(css, Does.Contain(".headline .trailing {\n    grid-column: 5;"));
            Assert.That(css, Does.Contain(".headline .chevron {\n    grid-column: 6;"));
            Assert.That(css, Does.Contain(".headline .detail {\n    grid-column: 2 / -1;"));
        });
    }

    [Test]
    public void Change_RootHasItsOwnScopeAttribute_SoTheChangeStyleApplies()
    {
        var cut = Context.Render<ListRow>(p => p.Add(x => x.Text, "Squat").Add(x => x.Change, new StatChange(ChangeDirection.Up, "5kg")));

        Assert.That(cut.Find(".change").Attributes.Any(a => a.Name.StartsWith("b-", StringComparison.Ordinal)), Is.True);
    }

    [Test]
    public void HeadlineLayout_PutsTheTextAndAsideOnOneLine_AndTheDetailUnderThem()
    {
        var cut = Context.Render<ListRow>(p => p
            .Add(x => x.Layout, ListRowLayout.Headline)
            .Add(x => x.Text, "Tue 20 Oct")
            .Add(x => x.Aside, "70kg × 3")
            .Add(x => x.Detail, "60×8 · 62.5×8 · 70×3"));

        Assert.Multiple(() =>
        {
            Assert.That(cut.Find(".row").ClassList, Does.Contain("headline"));
            Assert.That(cut.Find(".text").TextContent, Is.EqualTo("Tue 20 Oct"));
            Assert.That(cut.Find(".aside").TextContent, Is.EqualTo("70kg × 3"));
            Assert.That(cut.Find(".detail").TextContent, Is.EqualTo("60×8 · 62.5×8 · 70×3"));
        });
    }

    [Test]
    public void StackedLayout_IsTheDefault()
    {
        var cut = Context.Render<ListRow>(p => p.Add(x => x.Text, "A"));

        Assert.That(cut.Find(".row").ClassList, Does.Not.Contain("headline"));
    }

    [Test]
    public void Leading_ComesBeforeTheText()
    {
        var cut = Context.Render<ListRow>(p => p.Add(x => x.Text, "70kg × 3").Add(x => x.Leading, "<b>2</b>"));

        Assert.Multiple(() =>
        {
            Assert.That(cut.Find(".row").Children.First().ClassName, Is.EqualTo("leading"));
            Assert.That(cut.Find(".leading").TextContent, Is.EqualTo("2"));
        });
    }

    [TestCase(ChangeDirection.Up, "up", "up 5kg")]
    [TestCase(ChangeDirection.Down, "down", "down 5kg")]
    public void Change_ShowsAnArrowWithTheAmount_AndReadsAsUpOrDown(ChangeDirection direction, string cssClass, string spoken)
    {
        var cut = Context.Render<ListRow>(p => p.Add(x => x.Text, "Squat").Add(x => x.Change, new StatChange(direction, "5kg")));

        Assert.Multiple(() =>
        {
            Assert.That(cut.Find(".change").ClassList, Does.Contain(cssClass));
            Assert.That(cut.Find(".change").TextContent.Trim(), Does.Contain("5kg"));
            Assert.That(cut.Find(".change .visually-hidden").TextContent + "5kg", Is.EqualTo(spoken));
            Assert.That(cut.FindComponent<Icon>().Instance.Tone, Is.EqualTo(direction == ChangeDirection.Up ? IconTone.Success : IconTone.Error));
        });
    }

    [Test]
    public void Change_None_ShowsADashReadAsNoChange()
    {
        var cut = Context.Render<ListRow>(p => p.Add(x => x.Text, "Squat").Add(x => x.Change, new StatChange(ChangeDirection.None, "")));

        Assert.Multiple(() =>
        {
            Assert.That(cut.Find(".change").ClassList, Does.Contain("same"));
            Assert.That(cut.Find(".change .visually-hidden").TextContent, Is.EqualTo("no change"));
        });
    }

    [Test]
    public void Trailing_IsAfterTheAside_AndBeforeTheChevron()
    {
        var cut = Context.Render<ListRow>(p => p
            .Add(x => x.Text, "Set 1")
            .Add(x => x.Aside, "a")
            .Add(x => x.Trailing, "<i>x</i>")
            .Add(x => x.OnClick, () => { }));

        Assert.That(cut.Find("button").Children.TakeLast(3).Select(c => c.ClassName), Is.EqualTo(new[] { "aside", "trailing", "chevron" }));
    }

    [TestCase(2)]
    [TestCase(6)]
    public void HeadingLevel_MakesTheTextAHeadingOfThatLevel(int level)
    {
        var cut = Context.Render<ListRow>(p => p.Add(x => x.Text, "Bench Press").Add(x => x.HeadingLevel, level));

        var text = cut.Find(".text");
        Assert.Multiple(() =>
        {
            Assert.That(text.GetAttribute("role"), Is.EqualTo("heading"));
            Assert.That(text.GetAttribute("aria-level"), Is.EqualTo(level.ToString(System.Globalization.CultureInfo.InvariantCulture)));
            Assert.That(text.TextContent, Is.EqualTo("Bench Press"));
        });
    }

    [Test]
    public void HeadingLevel_Unset_LeavesTheTextPlain()
    {
        var cut = Context.Render<ListRow>(p => p.Add(x => x.Text, "Bench Press"));

        var text = cut.Find(".text");
        Assert.Multiple(() =>
        {
            Assert.That(text.HasAttribute("role"), Is.False);
            Assert.That(text.HasAttribute("aria-level"), Is.False);
        });
    }

    [TestCase(1)]
    [TestCase(7)]
    public void HeadingLevel_OutsideTwoToSix_Throws(int level)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Context.Render<ListRow>(p => p.Add(x => x.Text, "Bench Press").Add(x => x.HeadingLevel, level)));
    }

    [Test]
    public void OtherAttributes_GoOnTheRoot_OfAStaticAndATappableRow()
    {
        var plain = Context.Render<ListRow>(p => p.Add(x => x.Text, "a").Add(x => x.TestId, "row").AddUnmatched("data-wrap-ok", "").AddUnmatched("data-kind", "set"));
        var tappable = Context.Render<ListRow>(p => p.Add(x => x.Text, "a").Add(x => x.OnClick, () => { }).AddUnmatched("data-kind", "set"));

        Assert.Multiple(() =>
        {
            Assert.That(plain.Find("div.row").HasAttribute("data-wrap-ok"), Is.True);
            Assert.That(plain.Find("div.row").GetAttribute("data-kind"), Is.EqualTo("set"));
            Assert.That(plain.Find("div.row").GetAttribute("data-testid"), Is.EqualTo("row"));
            Assert.That(tappable.Find("button.row").GetAttribute("data-kind"), Is.EqualTo("set"));
        });
    }

    [Test]
    public void OtherAttributes_DoNotReplaceTheRowsOwn()
    {
        var cut = Context.Render<ListRow>(p => p.Add(x => x.Text, "a").Add(x => x.OnClick, () => { }).Add(x => x.TestId, "row")
            .AddUnmatched("type", "submit").AddUnmatched("class", "other").AddUnmatched("data-testid", "other"));

        var row = cut.Find("button");
        Assert.Multiple(() =>
        {
            Assert.That(row.GetAttribute("type"), Is.EqualTo("button"));
            Assert.That(row.ClassList, Does.Contain("row").And.Not.Contain("other"));
            Assert.That(row.GetAttribute("data-testid"), Is.EqualTo("row"));
        });
    }

    [Test]
    public void Texts_TakeTheFreeRoom_SoTheyStartAfterTheLeadingColumn()
    {
        var css = RepoFiles.Read("src", "Shields.UI", "Components", "Lists", "ListRow.razor.css");
        var rule = System.Text.RegularExpressions.Regex.Match(css, @"(?m)^\.texts\s*\{(?<rule>[^}]*)\}").Groups["rule"].Value;

        Assert.That(rule, Does.Contain("flex: 1;"));
    }

    private const string ListRowModule = "./_content/Shields.UI/Components/Lists/ListRow.razor.js";

    private static readonly IReadOnlyList<ListRowAction> DownloadOnly =
        [new ListRowAction(IconName.Download, "Download", ListRowActionTone.Primary)];

    private BunitJSModuleInterop SwipeModule()
    {
        var module = Context.JSInterop.SetupModule(ListRowModule);
        module.Mode = JSRuntimeMode.Loose;
        return module;
    }

    [Test]
    public void swipe_actions_render_one_chip_per_action()
    {
        SwipeModule();
        var cut = Context.Render<ListRow>(p => p
            .Add(x => x.Text, "Ep 116 — Swipe to download")
            .Add(x => x.OnClick, () => { })
            .Add(x => x.SwipeActions, new ListRowAction[]
            {
                new(IconName.Download, "Download", ListRowActionTone.Primary) { OnClick = EventCallback.Factory.Create(this, () => { }) },
                new(IconName.Close, "Cancel", ListRowActionTone.Secondary),
                new(IconName.Delete, "Remove", ListRowActionTone.Danger),
            }));

        Assert.Multiple(() =>
        {
            Assert.That(cut.FindAll(".swipeable[data-listrow]"), Has.Count.EqualTo(1));
            Assert.That(cut.FindAll(".act"), Has.Count.EqualTo(3));
            Assert.That(cut.FindAll(".chip.primary"), Has.Count.EqualTo(1));
            Assert.That(cut.FindAll(".chip.secondary"), Has.Count.EqualTo(1));
            Assert.That(cut.FindAll(".chip.danger"), Has.Count.EqualTo(1));
            Assert.That(cut.FindAll(".act .label").Select(l => l.TextContent), Is.EqualTo(new[] { "Download", "Cancel", "Remove" }));
            Assert.That(cut.FindComponents<Icon>().Select(i => i.Instance.Name), Does.Contain(IconName.Download));
        });
    }

    [Test]
    public void swipe_actions_attach_the_pan_gesture_to_the_row()
    {
        var module = SwipeModule();

        var cut = Context.Render<ListRow>(p => p
            .Add(x => x.Text, "Ep 116")
            .Add(x => x.OnClick, () => { })
            .Add(x => x.SwipeActions, DownloadOnly));

        var attach = module.Invocations["attach"].Single();
        Assert.Multiple(() =>
        {
            attach.Arguments[0].ShouldBeElementReferenceTo(cut.Find(".swipeable"));
            attach.Arguments[1].ShouldBeElementReferenceTo(cut.Find("button.row"));
            attach.Arguments[2].ShouldBeElementReferenceTo(cut.Find(".actions"));
        });
    }

    [Test]
    public async Task open_hides_chevron_trailing_and_aside()
    {
        SwipeModule();
        var cut = Context.Render<ListRow>(p => p
            .Add(x => x.Text, "Ep 116")
            .Add(x => x.Aside, "Strength")
            .Add(x => x.Trailing, "<i>x</i>")
            .Add(x => x.OnClick, () => { })
            .Add(x => x.SwipeActions, DownloadOnly));

        Assert.That(cut.FindAll(".trailing, .aside"), Has.Count.EqualTo(2));

        await cut.InvokeAsync(() => cut.Instance.SetOpenAsync(true));

        Assert.Multiple(() =>
        {
            Assert.That(cut.Find(".swipeable").ClassList, Does.Contain("open"));
            Assert.That(cut.FindAll(".chevron"), Is.Empty);
            Assert.That(cut.FindAll(".trailing"), Is.Empty);
            Assert.That(cut.FindAll(".aside"), Is.Empty);
        });
    }

    [Test]
    public async Task close_does_not_invoke_action()
    {
        SwipeModule();
        var clicked = 0;
        var acted = 0;
        var cut = Context.Render<ListRow>(p => p
            .Add(x => x.Text, "Ep 116")
            .Add(x => x.OnClick, () => clicked++)
            .Add(x => x.SwipeActions, new ListRowAction[] { new(IconName.Download, "Download", ListRowActionTone.Primary) { OnClick = EventCallback.Factory.Create(this, () => acted++) } }));

        await cut.InvokeAsync(() => cut.Instance.SetOpenAsync(true));
        cut.Find("button.row").Click();

        Assert.Multiple(() =>
        {
            Assert.That(clicked, Is.EqualTo(0));
            Assert.That(acted, Is.EqualTo(0));
            Assert.That(cut.Find(".swipeable").ClassList, Does.Not.Contain("open"));
        });
    }

    [Test]
    public async Task tapping_a_chip_invokes_its_callback_and_closes_the_row()
    {
        SwipeModule();
        var clicked = 0;
        var acted = 0;
        var cut = Context.Render<ListRow>(p => p
            .Add(x => x.Text, "Ep 116")
            .Add(x => x.OnClick, () => clicked++)
            .Add(x => x.SwipeActions, new ListRowAction[] { new(IconName.Download, "Download", ListRowActionTone.Primary) { OnClick = EventCallback.Factory.Create(this, () => acted++) } }));

        await cut.InvokeAsync(() => cut.Instance.SetOpenAsync(true));
        cut.Find(".act").Click();

        Assert.Multiple(() =>
        {
            Assert.That(acted, Is.EqualTo(1));
            Assert.That(clicked, Is.EqualTo(0));
            Assert.That(cut.Find(".swipeable").ClassList, Does.Not.Contain("open"));
        });
    }

    [Test]
    public async Task a_plain_content_re_render_keeps_the_open_row()
    {
        SwipeModule();
        var cut = Context.Render<ListRow>(p => p
            .Add(x => x.Text, "Ep 116")
            .Add(x => x.Detail, "Downloading · 5%")
            .Add(x => x.SwipeActions, DownloadOnly));
        await cut.InvokeAsync(() => cut.Instance.SetOpenAsync(true));

        // A fresh list instance with the same actions and a ticked download percent: the open row must survive.
        cut.Render(p => p
            .Add(x => x.Text, "Ep 116")
            .Add(x => x.Detail, "Downloading · 42%")
            .Add(x => x.SwipeActions, [new ListRowAction(IconName.Download, "Download", ListRowActionTone.Primary)]));

        Assert.Multiple(() =>
        {
            Assert.That(cut.Find(".swipeable").ClassList, Does.Contain("open"));
            Assert.That(cut.Find(".detail").TextContent, Is.EqualTo("Downloading · 42%"));
        });
    }

    [Test]
    public async Task fresh_callback_identities_keep_the_open_row()
    {
        SwipeModule();
        var cut = Context.Render<ListRow>(p => p
            .Add(x => x.Text, "Ep 116")
            .Add(x => x.SwipeActions, [new ListRowAction(IconName.Download, "Download", ListRowActionTone.Primary) { OnClick = EventCallback.Factory.Create(this, () => { }) }]));
        await cut.InvokeAsync(() => cut.Instance.SetOpenAsync(true));

        cut.Render(p => p
            .Add(x => x.Text, "Ep 116")
            .Add(x => x.SwipeActions, [new ListRowAction(IconName.Download, "Download", ListRowActionTone.Primary) { OnClick = EventCallback.Factory.Create(this, () => { }) }]));

        Assert.That(cut.Find(".swipeable").ClassList, Does.Contain("open"));
    }

    [Test]
    public async Task a_changed_action_set_closes_the_open_row()
    {
        SwipeModule();
        var cut = Context.Render<ListRow>(p => p
            .Add(x => x.Text, "Ep 116")
            .Add(x => x.SwipeActions, DownloadOnly));
        await cut.InvokeAsync(() => cut.Instance.SetOpenAsync(true));

        cut.Render(p => p
            .Add(x => x.Text, "Ep 116")
            .Add(x => x.SwipeActions, [new ListRowAction(IconName.Delete, "Remove", ListRowActionTone.Danger)]));

        Assert.Multiple(() =>
        {
            Assert.That(cut.Find(".swipeable").ClassList, Does.Not.Contain("open"));
            Assert.That(cut.FindAll(".act .label").Select(l => l.TextContent), Is.EqualTo(new[] { "Remove" }));
        });
    }

    [Test]
    public async Task removing_the_actions_closes_the_open_row()
    {
        SwipeModule();
        var cut = Context.Render<ListRow>(p => p
            .Add(x => x.Text, "Ep 116")
            .Add(x => x.SwipeActions, DownloadOnly));
        await cut.InvokeAsync(() => cut.Instance.SetOpenAsync(true));

        cut.Render(p => p
            .Add(x => x.Text, "Ep 116")
            .Add(x => x.SwipeActions, null));

        Assert.That(cut.FindAll(".swipeable, [data-listrow], .actions"), Is.Empty);
    }

    [Test]
    public void no_actions_markup_unchanged()
    {
        var module = SwipeModule();
        var tappable = Context.Render<ListRow>(p => p
            .Add(x => x.Text, "Workouts")
            .Add(x => x.Trailing, "<i>x</i>")
            .Add(x => x.OnClick, () => { }));
        var plain = Context.Render<ListRow>(p => p
            .Add(x => x.Text, "Workouts")
            .Add(x => x.Trailing, "<i>x</i>"));

        Assert.Multiple(() =>
        {
            Assert.That(tappable.Find("button.row").ClassList, Is.EquivalentTo(new[] { "row", "clickable" }));
            Assert.That(tappable.Find("button.row").Children.TakeLast(1).Select(c => c.ClassName), Is.EqualTo(new[] { "chevron" }));
            Assert.That(tappable.FindAll(".trailing"), Has.Count.EqualTo(1));
            Assert.That(plain.Find("div.row").ClassList, Is.EquivalentTo(new[] { "row" }));
            Assert.That(tappable.FindAll(".swipeable, [data-listrow], .actions"), Is.Empty);
            Assert.That(plain.FindAll(".swipeable, [data-listrow], .actions"), Is.Empty);
            Assert.That(module.Invocations, Is.Empty);
        });
    }

    [Test]
    public void swipe_attach_fails_logs_it_and_renders_the_row()
    {
        var logger = new RecordingLogger<ListRow>();
        Context.Services.AddSingleton<ILogger<ListRow>>(logger);
        Context.JSInterop.SetupModule(ListRowModule).SetupVoid("attach", _ => true).SetException(new JSException("Attach failed"));

        var cut = Context.Render<ListRow>(p => p
            .Add(x => x.Text, "Ep 116")
            .Add(x => x.SwipeActions, DownloadOnly));

        Assert.Multiple(() =>
        {
            Assert.That(cut.Find(".text").TextContent, Is.EqualTo("Ep 116"));
            Assert.That(logger.Records, Is.EqualTo(new[] { ((int)KitEvent.ListRowSwipeFailed, LogLevel.Warning, "Setting up or resetting the swipe gesture failed") }));
        });
    }

    [Test]
    public async Task disposed_detaches_the_pan_gesture()
    {
        var module = SwipeModule();
        var cut = Context.Render<ListRow>(p => p
            .Add(x => x.Text, "Ep 116")
            .Add(x => x.SwipeActions, DownloadOnly));
        var host = cut.Find(".swipeable");

        await Context.DisposeComponentsAsync();

        module.Invocations["detach"].Single().Arguments[0].ShouldBeElementReferenceTo(host);
    }

    [Test]
    public void Css_reduced_motion_drops_the_reveal_transitions()
    {
        var css = RepoFiles.Read("src", "Shields.UI", "Components", "Lists", "ListRow.razor.css");

        Assert.That(css, Does.Contain("@media (prefers-reduced-motion: reduce) {\n    .swipeable > .row,\n    .swipeable > .actions {\n        transition: none;"));
    }

    [Test]
    public void Css_open_and_dragging_rows_get_an_opaque_background_so_the_chips_do_not_show_through()
    {
        var css = RepoFiles.Read("src", "Shields.UI", "Components", "Lists", "ListRow.razor.css");

        Assert.That(css, Does.Contain(".open > .row,\n.dragging > .row {\n    background-color: var(--color-bg);"));
    }

    [Test]
    public void Css_open_state_reveals_the_strip_inside_the_row_without_moving_the_row()
    {
        var css = RepoFiles.Read("src", "Shields.UI", "Components", "Lists", "ListRow.razor.css");
        var openRow = System.Text.RegularExpressions.Regex.Match(css, @"(?m)^\.open > \.row\s*\{(?<body>[^}]*)\}").Groups["body"].Value;
        var openActions = System.Text.RegularExpressions.Regex.Match(css, @"(?m)^\.open > \.actions\s*\{(?<body>[^}]*)\}").Groups["body"].Value;

        Assert.Multiple(() =>
        {
            Assert.That(openRow, Does.Contain("padding-right: var(--list-row-swipe-reveal);"));
            Assert.That(openRow, Does.Not.Contain("transform"));
            Assert.That(openActions, Does.Contain("width: var(--list-row-swipe-reveal);"));
            Assert.That(openActions, Does.Contain("visibility: visible;"));
        });
    }

    [Test]
    public void Css_open_texts_truncate_to_one_line_so_the_row_stays_compact()
    {
        var css = RepoFiles.Read("src", "Shields.UI", "Components", "Lists", "ListRow.razor.css");

        Assert.That(css, Does.Contain(".open .text,\n.dragging .text,\n.open .detail,\n.dragging .detail {\n    overflow: hidden;\n    white-space: nowrap;\n    text-overflow: ellipsis;"));
    }

    [Test]
    public void Css_the_chip_circle_shrinks_while_the_tap_target_and_row_room_stay()
    {
        var css = RepoFiles.Read("src", "Shields.UI", "Components", "Lists", "ListRow.razor.css");

        Assert.Multiple(() =>
        {
            Assert.That(Rule(css, ".chip"), Does.Contain("width: var(--list-row-swipe-chip);"));
            Assert.That(Rule(css, ".chip"), Does.Contain("height: var(--list-row-swipe-chip);"));
            Assert.That(Rule(css, ".act"), Does.Contain("min-height: var(--touch-target);"));
            Assert.That(Rule(css, ".open > .row"), Does.Contain("min-height: calc(var(--list-row-swipe-chip) + var(--space-1) + var(--font-size-xs) * var(--line-height) + var(--space-2));"));
        });
    }

    [Test]
    public void swipe_actions_set_the_reveal_width_to_their_count()
    {
        SwipeModule();
        var cut = Context.Render<ListRow>(p => p
            .Add(x => x.Text, "Ep 116")
            .Add(x => x.SwipeActions, new ListRowAction[]
            {
                new(IconName.Download, "Download", ListRowActionTone.Primary),
                new(IconName.Close, "Cancel", ListRowActionTone.Secondary),
                new(IconName.Delete, "Remove", ListRowActionTone.Danger),
            }));

        Assert.That(cut.Find(".swipeable").GetAttribute("style"), Does.Contain("calc(var(--list-row-swipe-column) * 3)"));
    }

    [Test]
    public void empty_actions_render_like_null_and_attach_nothing()
    {
        var module = SwipeModule();
        var cut = Context.Render<ListRow>(p => p
            .Add(x => x.Text, "Ep 116")
            .Add(x => x.OnClick, () => { })
            .Add(x => x.SwipeActions, []));

        Assert.Multiple(() =>
        {
            Assert.That(cut.FindAll(".swipeable, [data-listrow], .actions"), Is.Empty);
            Assert.That(cut.Find("button.row").ClassList, Is.EquivalentTo(new[] { "row", "clickable" }));
            Assert.That(module.Invocations, Is.Empty);
        });
    }

    [Test]
    public void swipe_actions_set_after_the_first_render_attach_the_gesture()
    {
        var module = SwipeModule();
        var cut = Context.Render<ListRow>(p => p
            .Add(x => x.Text, "Ep 116")
            .Add(x => x.OnClick, () => { }));
        Assert.That(module.Invocations, Is.Empty);

        cut.Render(p => p
            .Add(x => x.Text, "Ep 116")
            .Add(x => x.OnClick, () => { })
            .Add(x => x.SwipeActions, DownloadOnly));

        var attach = module.Invocations["attach"].Single();
        Assert.Multiple(() =>
        {
            attach.Arguments[0].ShouldBeElementReferenceTo(cut.Find(".swipeable"));
            attach.Arguments[1].ShouldBeElementReferenceTo(cut.Find("button.row"));
            attach.Arguments[2].ShouldBeElementReferenceTo(cut.Find(".actions"));
        });
    }

    [Test]
    public void swipe_actions_removed_again_detach_the_gesture()
    {
        var module = SwipeModule();
        var cut = Context.Render<ListRow>(p => p
            .Add(x => x.Text, "Ep 116")
            .Add(x => x.SwipeActions, DownloadOnly));

        cut.Render(p => p
            .Add(x => x.Text, "Ep 116")
            .Add(x => x.SwipeActions, null));

        // The swipeable element is gone by the time detach runs, so the argument stays a call-count check.
        Assert.That(module.Invocations["detach"], Has.Count.EqualTo(1));
        Assert.That(cut.FindAll(".swipeable, [data-listrow], .actions"), Is.Empty);
    }
}
