using Microsoft.AspNetCore.Components;
using Shields.UI.Components.Actions;

namespace Shields.UI.Components.Lists;

/// <summary>One action a <see cref="ListRow"/> reveals on swipe: an icon, a label, a tone and the callback the tap runs.</summary>
/// <param name="Icon">Glyph drawn on the chip.</param>
/// <param name="Label">Word under the chip, and the button's accessible name.</param>
/// <param name="Tone">Which fill the chip takes: the row's main action, a frequent one, or one that cannot be undone.</param>
public sealed record ListRowAction(IconName Icon, string Label, ListRowActionTone Tone)
{
    /// <summary>Run when the chip is tapped; the row closes itself afterwards.</summary>
    public EventCallback OnClick { get; init; }
}
