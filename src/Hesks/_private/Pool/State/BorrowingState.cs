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

   ///<summary>Starts a program, or returns null if programs are bound to the borrower, and that has ended.</summary>
   public Process? AddProgramUnlessBorrowerEnded(ProcessHandleTable holderHandles, ObsoleteHandles obsoleteHandles, Func<IReadOnlyList<Job>, Process> startInJobs)
   {
      RemoveEndedPrograms(holderHandles, obsoleteHandles);
      using var jobs = new ProgramJobs(ProgramLifetime);

      // Before the program starts. If the borrower ends from here on, Windows ends the program once this process has closed its own handle to the lifetime job.
      if(jobs.AddUnlessBorrowerEnded(holderHandles, Borrower) is not {} program) return null;
      try
      {
         var process = startInJobs(jobs.All);
         Programs.Add(program);
         return process;
      }
      catch
      {
         var unusedHandles = new ObsoleteHandles();
         program.DiscardTrackingJob(holderHandles, unusedHandles);
         program.DiscardLifetimeJob(Borrower, unusedHandles);
         unusedHandles.CloseAll();
         throw;
      }
   }

   public bool HasProgram(Process program, ProcessHandleTable holderHandles) => Programs.Any(it => it.Contains(program, holderHandles));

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
