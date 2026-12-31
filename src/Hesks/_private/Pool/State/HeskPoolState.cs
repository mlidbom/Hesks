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
      var holder = GetOrStartHolder();
      var hesk = Hesks.FirstOrDefault(it => it.IsFree(holder)) ?? CreateHesk(poolName, holder);
      hesk.Borrow(programLifetime, holder, obsoleteHandles);
      return hesk;
   }

   public BorrowingState GetBorrowing(string heskName) =>
      FindRunningHolder() is {} holder && Hesks.SingleOrDefault(it => it.Name == heskName) is { Borrowing: {} borrowing } hesk && !hesk.IsFree(holder)
         ? borrowing
         : throw new HeskNotBorrowedException(heskName);

   public Process AddProgram(string heskName, Guid borrowingId, ObsoleteHandles obsoleteHandles, Func<IReadOnlyList<Job>, Process> startInJobs)
   {
      var borrowing = GetBorrowing(heskName);
      if(borrowing.Id != borrowingId) throw new HeskNotBorrowedException(heskName);
      return borrowing.AddProgram(new ProcessHandleTable(Holder!), obsoleteHandles, startInJobs);
   }

   public IReadOnlyList<Job>? FindTrackingJobs(Guid borrowingId) =>
      FindRunningHolder() is {} holder && FindBorrowing(borrowingId) is {} borrowing ? borrowing.GetTrackingJobs(holder) : null;

   public void Release(Guid borrowingId, ObsoleteHandles obsoleteHandles) => FindBorrowing(borrowingId)?.Release(obsoleteHandles);

   BorrowingState? FindBorrowing(Guid id) => Hesks.Select(it => it.Borrowing).SingleOrDefault(it => it?.Id == id);

   HeskState CreateHesk(string poolName, ProcessHandleTable holder)
   {
      var hesk = new HeskState { Name = GetUnusedDesktopName(poolName) };
      using var desktop = Desktop.Create(hesk.Name);
      holder.Add(desktop.Handle);
      Hesks.Add(hesk);
      return hesk;
   }

   // A desktop can exist without being in Hesks: programs can still run on it after its holder was ended.
   static string GetUnusedDesktopName(string poolName) => Enumerable.Range(1, int.MaxValue).Select(it => $"{poolName}.{it}").First(it => !Desktop.Exists(it));

   ProcessHandleTable? FindRunningHolder() => Holder is { IsRunning: true } ? new ProcessHandleTable(Holder) : null;

   ProcessHandleTable GetOrStartHolder()
   {
      if(FindRunningHolder() is {} running) return running;
      Hesks.Clear();
      Holder = HandleHolder.Start();
      return new ProcessHandleTable(Holder);
   }
}
