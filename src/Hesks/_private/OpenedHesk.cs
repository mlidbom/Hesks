using Hesks._private.Pool;
using Hesks._private.Windows.Desktops;

namespace Hesks._private;

///<summary>A hesk that this process has opened while somebody has borrowed it.</summary>
sealed class OpenedHesk(HeskPool pool, Desktop desktop, BorrowingReference borrowing) : Hesk(pool, desktop, borrowing)
{
   ///<summary>Does nothing: the hesk and the programs on it are the borrower's.</summary>
   protected override void EndUse() {}
}
