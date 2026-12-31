using System.Diagnostics;
using Hesks._private.Windows.Jobs;
using Hesks._private.Windows.Processes;

namespace Hesks._private.Pool.State;

///<summary>One borrowing of a hesk, from when it is borrowed until the borrower is done with it and its programs have ended.</summary>
sealed class BorrowingState
{
   public required Guid Id { get; init; }

   ///<summary>The process that borrowed the hesk, until it disposes the <see cref="IHesk"/>.</summary>
   public required ProcessIdentity? Borrower { get; set; }

   public required ProgramLifetime ProgramLifetime { get; init; }

   public List<ProgramState> Programs { get; set; } = [];

   ///<summary>A borrowing by this process.</summary>
   public static BorrowingState New(ProgramLifetime programLifetime) => new() { Id = Guid.NewGuid(), Borrower = ProcessIdentity.Current, ProgramLifetime = programLifetime };

   public bool HasEnded(ProcessHandleTable holderHandles) => Borrower is not { IsRunning: true } && Programs.All(it => it.HasEnded(holderHandles));

   public Process AddProgram(ProcessHandleTable holderHandles, ObsoleteHandles obsoleteHandles, Func<IReadOnlyList<Job>, Process> startInJobs)
   {
      RemoveEndedPrograms(holderHandles, obsoleteHandles);
      using var jobs = new ProgramJobs(ProgramLifetime);
      var process = startInJobs(jobs.All);
      //bug: The borrowing is ongoing until its programs have ended, also when its borrower has crashed. If the borrower has, and the programs are bound to it, AddTo throws a Win32Exception or an
      //   InvalidOperationException, where IHesk.Start and IHesk.Add promise a HeskNotBorrowedException. It also leaves the handle to the tracking job open in the HandleHolder. Seen in 15 of 15 runs in which
      //   another process started programs through IHesk.Open while the borrower was killed. Refuse to add a program that is bound to a borrower that doesn't run, before starting it.
      Programs.Add(jobs.AddTo(holderHandles, Borrower));
      return process;
   }

   public IReadOnlyList<Job> GetTrackingJobs(ProcessHandleTable holderHandles) => [.. Programs.Select(it => it.GetTrackingJob(holderHandles))];

   ///<summary>Records that the borrower is done with the hesk. The borrowing ends once its programs have ended too.</summary>
   public void Release(ObsoleteHandles obsoleteHandles)
   {
      Programs = [.. Programs.Select(it => it.DiscardLifetimeJob(Borrower, obsoleteHandles))];
      Borrower = null;
   }

   public void DiscardTrackingJobs(ProcessHandleTable holderHandles, ObsoleteHandles obsoleteHandles) =>
      Programs.ForEach(it => it.DiscardTrackingJob(holderHandles, obsoleteHandles));

   void RemoveEndedPrograms(ProcessHandleTable holderHandles, ObsoleteHandles obsoleteHandles)
   {
      foreach(var ended in Programs.Where(it => it.HasEnded(holderHandles)).ToList())
      {
         ended.DiscardTrackingJob(holderHandles, obsoleteHandles);
         ended.DiscardLifetimeJob(Borrower, obsoleteHandles);
         Programs.Remove(ended);
      }
   }
}
