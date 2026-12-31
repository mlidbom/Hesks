using System.Diagnostics;
using Hesks._private.Windows.Desktops;
using Hesks._private.Windows.Jobs;
using Hesks._private.Windows.Processes;

namespace Hesks._private.Pool.State;

///<summary>What the processes that share a <see cref="HeskPool"/> know about its hesks. Stored as JSON.</summary>
sealed class HeskPoolState
{
   ///<summary>The <see cref="HandleHolder"/> that holds the hesks open. What is stored here is about nothing that exists once it has ended.</summary>
   public ProcessIdentity? Holder { get; set; }

   public List<HeskState> Hesks { get; set; } = [];

   public HeskState Borrow(string poolName, ProgramLifetime programLifetime, ObsoleteHandles obsoleteHandles)
   {
      var holderHandles = FindHolderHandles() ?? StartNewHolder();
      var hesk = Hesks.FirstOrDefault(it => it.IsFree(holderHandles)) ?? CreateHesk(poolName, holderHandles);
      hesk.Borrow(programLifetime, holderHandles, obsoleteHandles);
      return hesk;
   }

   public BorrowingState GetBorrowing(string heskName) => FindOngoingBorrowing(heskName) ?? throw new HeskNotBorrowedException(heskName);

   public Process AddProgram(string heskName, Guid borrowingId, ObsoleteHandles obsoleteHandles, Func<IReadOnlyList<Job>, Process> startInJobs)
   {
      var borrowing = GetBorrowing(heskName);
      return (borrowing.Id == borrowingId ? borrowing.AddProgramUnlessBorrowerEnded(new ProcessHandleTable(Holder!), obsoleteHandles, startInJobs) : null)
          ?? throw new HeskNotBorrowedException(heskName);
   }

   public IReadOnlyList<Job>? FindTrackingJobs(Guid borrowingId) =>
      FindHolderHandles() is {} holderHandles ? FindBorrowing(borrowingId)?.GetTrackingJobs(holderHandles) : null;

   public void Release(Guid borrowingId, ObsoleteHandles obsoleteHandles) => FindBorrowing(borrowingId)?.Release(obsoleteHandles);

   BorrowingState? FindOngoingBorrowing(string heskName) =>
      FindHolderHandles() is {} holderHandles ? Hesks.SingleOrDefault(it => it.Name == heskName)?.FindOngoingBorrowing(holderHandles) : null;

   BorrowingState? FindBorrowing(Guid id) => Hesks.Select(it => it.Borrowing).SingleOrDefault(it => it?.Id == id);

   HeskState CreateHesk(string poolName, ProcessHandleTable holderHandles)
   {
      var hesk = new HeskState { Name = GetUnusedDesktopName(poolName) };
      using var desktop = Desktop.Create(hesk.Name);
      holderHandles.Add(desktop.Handle);
      Hesks.Add(hesk);
      return hesk;
   }

   ///<summary>A desktop can exist without being in <see cref="Hesks"/>: programs can still run on it after its <see cref="Holder"/> was ended.</summary>
   static string GetUnusedDesktopName(string poolName) => Enumerable.Range(1, int.MaxValue).Select(it => $"{poolName}.{it}").First(it => !Desktop.Exists(it));

   ///<summary>Returns null if the <see cref="Holder"/> has ended, or was never started.</summary>
   ProcessHandleTable? FindHolderHandles() => Holder is { IsRunning: true } ? new ProcessHandleTable(Holder) : null;

   ///<summary>Forgets the hesks of the previous <see cref="Holder"/>, which nothing holds open since it ended.</summary>
   ProcessHandleTable StartNewHolder()
   {
      Hesks.Clear();
      Holder = HandleHolder.Start();
      return new ProcessHandleTable(Holder);
   }
}
