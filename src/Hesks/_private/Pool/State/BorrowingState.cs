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

   public List<ProgramJobHandles> Programs { get; set; } = [];

   public bool HasEnded(ProcessHandleTable holder) => Borrower is not { IsRunning: true } && !Programs.Any(it => it.HasRunningProcesses(holder));

   public Process AddProgram(ProcessHandleTable holder, ObsoleteHandles obsoleteHandles, Func<IReadOnlyList<Job>, Process> startInJobs)
   {
      var borrower = ProgramLifetime == ProgramLifetime.BoundToBorrower ? new ProcessHandleTable(Borrower!) : null;
      RemoveEndedPrograms(holder, borrower, obsoleteHandles);

      // One job for all programs of a borrowing would not do. Windows refuses to add a process that is in another job already, unless the two jobs can be nested:
      // two programs that were started by processes in different jobs, such as those of two saigents, can't be in one.
      using var trackingJob = Job.New();
      using var lifetimeJob = borrower is null ? null : Job.NewKillOnClose();
      var process = startInJobs(lifetimeJob is null ? [trackingJob] : [trackingJob, lifetimeJob]);
      Programs.Add(new ProgramJobHandles(holder.Add(trackingJob.Handle), lifetimeJob is null ? null : borrower!.Add(lifetimeJob.Handle)));
      return process;
   }

   public IReadOnlyList<Job> GetTrackingJobs(ProcessHandleTable holder) => [.. Programs.Select(it => it.GetTrackingJob(holder))];

   public void Release(ObsoleteHandles obsoleteHandles)
   {
      DiscardLifetimeJobs(Programs, new ProcessHandleTable(Borrower!), obsoleteHandles);
      Programs = [.. Programs.Select(it => it with { LifetimeJob = null })];
      Borrower = null;
   }

   public void DiscardTrackingJobs(ProcessHandleTable holder, ObsoleteHandles obsoleteHandles) => DiscardTrackingJobs(Programs, holder, obsoleteHandles);

   void RemoveEndedPrograms(ProcessHandleTable holder, ProcessHandleTable? borrower, ObsoleteHandles obsoleteHandles)
   {
      var ended = Programs.Where(it => !it.HasRunningProcesses(holder)).ToList();
      DiscardTrackingJobs(ended, holder, obsoleteHandles);
      if(borrower is not null) DiscardLifetimeJobs(ended, borrower, obsoleteHandles);
      Programs = [.. Programs.Except(ended)];
   }

   static void DiscardTrackingJobs(IEnumerable<ProgramJobHandles> programs, ProcessHandleTable holder, ObsoleteHandles obsoleteHandles)
   {
      foreach(var program in programs) obsoleteHandles.Add(holder, program.TrackingJob);
   }

   static void DiscardLifetimeJobs(IEnumerable<ProgramJobHandles> programs, ProcessHandleTable borrower, ObsoleteHandles obsoleteHandles)
   {
      foreach(var program in programs)
         if(program.LifetimeJob is {} lifetimeJob)
            obsoleteHandles.Add(borrower, lifetimeJob);
   }
}
