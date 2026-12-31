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

   public BorrowingReference Borrow(string poolName, ProgramLifetime programLifetime, ObsoleteHandles obsoleteHandles)
   {
      var holderHandles = FindHolderHandles() ?? StartNewHolder();
      var hesk = Hesks.FirstOrDefault(it => it.IsFree(holderHandles)) ?? CreateHesk(poolName, holderHandles);
      return CreateReference(hesk.Name, hesk.Borrow(programLifetime, holderHandles, obsoleteHandles));
   }

   public BorrowingReference GetBorrowing(Process program) =>
      FindHolderHandles() is {} holderHandles
      && Hesks.FirstOrDefault(it => it.Borrowing?.HasProgram(program, holderHandles) is true) is { Borrowing: {} borrowing } hesk
      && !program.HasExited // Checked last, because it can exit at any time.
         ? CreateReference(hesk.Name, borrowing)
         : throw HeskNotBorrowedException.ForProgram(program);

   public Process AddProgram(BorrowingReference reference, ObsoleteHandles obsoleteHandles, Func<IReadOnlyList<Job>, Process> startInJobs)
   {
      var holderHandles = GetHolderHandles(reference);
      return (FindBorrowing(reference) is {} borrowing && !borrowing.HasEnded(holderHandles) ? borrowing.AddProgramUnlessBorrowerEnded(holderHandles, obsoleteHandles, startInJobs) : null)
          ?? throw HeskNotBorrowedException.ForReleasedHesk(reference.HeskName);
   }

   public IReadOnlyList<Job> GetTrackingJobs(BorrowingReference reference)
   {
      var holderHandles = GetHolderHandles(reference);
      return FindBorrowing(reference)?.GetTrackingJobs(holderHandles) ?? [];
   }

   public void Release(BorrowingReference reference, ObsoleteHandles obsoleteHandles) => FindBorrowing(reference)?.Release(obsoleteHandles);

   BorrowingState? FindBorrowing(BorrowingReference reference) => Hesks.Select(it => it.Borrowing).SingleOrDefault(it => it?.Id == reference.Id);

   BorrowingReference CreateReference(string heskName, BorrowingState borrowing) => new(heskName, borrowing.Id, Holder!);

   ProcessHandleTable GetHolderHandles(BorrowingReference reference) =>
      Holder == reference.Holder && FindHolderHandles() is {} holderHandles ? holderHandles : throw HeskNotBorrowedException.ForLostHesk(reference.HeskName);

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
