using Hesks._private.Windows.Processes;

namespace Hesks._private.Pool.State;

///<summary>One hesk of a <see cref="HeskPool"/>.</summary>
sealed class HeskState
{
   public required string Name { get; init; }

   ///<summary>The last borrowing, which may have ended.</summary>
   public BorrowingState? Borrowing { get; set; }

   public bool IsFree(ProcessHandleTable holderHandles) => FindOngoingBorrowing(holderHandles) is null;

   public BorrowingState? FindOngoingBorrowing(ProcessHandleTable holderHandles) => Borrowing?.HasEnded(holderHandles) is false ? Borrowing : null;

   public BorrowingState Borrow(ProgramLifetime programLifetime, ProcessHandleTable holderHandles, ObsoleteHandles obsoleteHandles)
   {
      Borrowing?.DiscardTrackingJobs(holderHandles, obsoleteHandles);
      return Borrowing = BorrowingState.New(programLifetime);
   }
}
