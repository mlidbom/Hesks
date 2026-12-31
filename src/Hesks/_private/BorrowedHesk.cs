using Hesks._private.Pool;
using Hesks._private.Windows.Desktops;
using Hesks._private.Windows.Jobs;

namespace Hesks._private;

///<summary>A hesk that this process has borrowed.</summary>
sealed class BorrowedHesk(HeskPool pool, Desktop desktop, Guid borrowingId, ProgramLifetime programLifetime) : Hesk(pool, desktop, borrowingId)
{
   protected override void EndUse()
   {
      //review: If this throws a TimeoutException, the hesk isn't released, so it stays borrowed until this process exits.
      if(programLifetime == ProgramLifetime.BoundToBorrower) TerminateAllPrograms();
      Release();
   }

   ///<summary>The hesk can't be released while this process borrows it, so its programs are lost, not ended: the <see cref="HandleHolder"/> has ended.</summary>
   protected override IReadOnlyList<Job> GetTrackingJobsOfMissingBorrowing() => throw new HeskNotBorrowedException(Name);
}
