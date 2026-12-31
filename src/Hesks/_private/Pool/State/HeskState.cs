using Hesks._private.Windows.Processes;

namespace Hesks._private.Pool.State;

///<summary>One hesk of a <see cref="HeskPool"/>.</summary>
sealed class HeskState
{
   public required string Name { get; init; }

   ///<summary>The last borrowing, which may have ended.</summary>
   public BorrowingState? Borrowing { get; set; }

   public bool IsFree(ProcessHandleTable holder) => Borrowing is null || Borrowing.HasEnded(holder);

   public void Borrow(ProgramLifetime programLifetime, ProcessHandleTable holder, ObsoleteHandles obsoleteHandles)
   {
      Borrowing?.DiscardTrackingJobs(holder, obsoleteHandles);
      Borrowing = new BorrowingState { Id = Guid.NewGuid(), Borrower = ProcessIdentity.Current, ProgramLifetime = programLifetime };
   }
}
