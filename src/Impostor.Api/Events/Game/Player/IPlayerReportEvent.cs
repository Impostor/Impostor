using Impostor.Api.Innersloth;
using Impostor.Api.Net;

namespace Impostor.Api.Events.Player
{
    /// <summary>
    ///     Raised when a player submits an in-game player report.
    /// </summary>
    public interface IPlayerReportEvent : IPlayerEvent
    {
        /// <summary>
        ///     Gets the <see cref="IClient" /> that is being reported, or <c>null</c> when the reported
        ///     client could not be resolved inside the reporter's game.
        /// </summary>
        IClient? ReportedClient { get; }

        /// <summary>
        ///     Gets the reason the reporter selected.
        /// </summary>
        ReportReasons Reason { get; }

        /// <summary>
        ///     Gets or sets the outcome that is sent back to the reporter.
        /// </summary>
        ReportOutcome Outcome { get; set; }
    }
}
