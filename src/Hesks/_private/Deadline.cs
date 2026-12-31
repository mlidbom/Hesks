using System.Diagnostics;

namespace Hesks._private;

///<summary>When several waits that share one timeout must have ended.</summary>
sealed class Deadline(TimeSpan timeout)
{
   readonly Stopwatch _sinceStart = Stopwatch.StartNew();

   public bool HasPassed => _sinceStart.Elapsed > timeout;

   ///<summary>Zero once the deadline has passed.</summary>
   public TimeSpan Remaining => HasPassed ? TimeSpan.Zero : timeout - _sinceStart.Elapsed;
}
