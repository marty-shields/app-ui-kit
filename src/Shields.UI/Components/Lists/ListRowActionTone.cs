namespace Shields.UI.Components.Lists;

/// <summary>Fill of the chip a <see cref="ListRow"/> reveals on swipe.</summary>
public enum ListRowActionTone
{
    /// <summary>The row's main action: the primary fill with its on-colour.</summary>
    Primary,

    /// <summary>A frequent action that is not the row's point: the secondary fill with its on-colour.</summary>
    Secondary,

    /// <summary>An action that cannot be undone, such as remove: the danger fill with its on-colour.</summary>
    Danger,
}
