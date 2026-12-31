using Hesks._private.Windows.Processes;

namespace Hesks._private.Pool;

///<summary>Identifies one borrowing of a hesk, as distinct from later borrowings of the same hesk.</summary>
///<remarks>It names the <see cref="HandleHolder"/> that held the hesk open when it was borrowed, because nothing knows which programs are on the hesk once that has ended.</remarks>
sealed record BorrowingReference(string HeskName, Guid Id, ProcessIdentity Holder);
