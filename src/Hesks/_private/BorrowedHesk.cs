using Hesks._private.Pool;
using Hesks._private.Windows.Desktops;
using Hesks._private.Windows.Jobs;

namespace Hesks._private;

///<summary>A hesk that this process has borrowed.</summary>
sealed class BorrowedHesk(HeskPool pool, Desktop desktop, Guid borrowingId, ProgramLifetime programLifetime) : Hesk(pool, desktop, borrowingId)
{
   protected override void EndUse()
   {
      try
      {
         if(programLifetime == ProgramLifetime.BoundToBorrower) TerminateAllPrograms();
      }
      finally
      {
         Release(); // Also if a program has not ended in time. The hesk then stays borrowed until it has.
      }
   }

   ///<summary>The hesk can't be released while this process borrows it, so its programs are lost, not ended: the <see cref="HandleHolder"/> has ended.</summary>
   protected override IReadOnlyList<Job> GetTrackingJobsOfMissingBorrowing() => throw new HeskNotBorrowedException(Name);
}
