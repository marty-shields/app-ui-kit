using Microsoft.Extensions.Logging;
using Shields.UI.Logging;

namespace Shields.UI.Components.Lists;

public partial class ListRow
{
    private static partial class Log
    {
        [LoggerMessage((int)KitEvent.ListRowSwipeFailed, LogLevel.Warning, "Setting up or resetting the swipe gesture failed")]
        public static partial void SwipeFailed(ILogger logger, Exception exception);
    }
}
