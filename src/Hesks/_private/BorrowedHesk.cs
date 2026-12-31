using Hesks._private.Pool;
using Hesks._private.Windows.Desktops;

namespace Hesks._private;

///<summary>A hesk that this process has borrowed.</summary>
sealed class BorrowedHesk(HeskPool pool, Desktop desktop, BorrowingReference borrowing, ProgramLifetime programLifetime) : Hesk(pool, desktop, borrowing)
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
}
