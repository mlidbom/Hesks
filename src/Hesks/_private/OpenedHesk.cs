using Hesks._private.Pool;
using Hesks._private.Windows.Desktops;
using Hesks._private.Windows.Jobs;

namespace Hesks._private;

///<summary>A hesk that this process has opened while somebody has borrowed it.</summary>
sealed class OpenedHesk(HeskPool pool, Desktop desktop, Guid borrowingId) : Hesk(pool, desktop, borrowingId)
{
   ///<summary>Does nothing: the hesk and the programs on it are the borrower's.</summary>
   protected override void EndUse() {}

   ///<summary>None: the hesk has been released, which it is only once its programs have ended.</summary>
   protected override IReadOnlyList<Job> GetTrackingJobsOfMissingBorrowing() => [];
}
