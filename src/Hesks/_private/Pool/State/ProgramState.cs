using System.Diagnostics;
using Hesks._private.Windows.Jobs;
using Hesks._private.Windows.Processes;

namespace Hesks._private.Pool.State;

///<summary>A program on a hesk, with all that it starts too: the jobs that contain them. Each is a handle in another process, as its value there.</summary>
///<param name="TrackingJob">In the <see cref="HandleHolder"/>. Shows whether anything of the program still runs, whatever has become of the processes that started it.</param>
///<param name="LifetimeJob">In the borrower, and nowhere else, so that Windows ends the program when the borrower exits or crashes.<br/>
/// Null for <see cref="ProgramLifetime.Independent"/>, and once the borrower has released the hesk.</param>
sealed record ProgramState(long TrackingJob, long? LifetimeJob)
{
   public Job GetTrackingJob(ProcessHandleTable holderHandles) => new(holderHandles.Duplicate<SafeJobHandle>(TrackingJob));

   public bool HasEnded(ProcessHandleTable holderHandles)
   {
      using var job = GetTrackingJob(holderHandles);
      return !job.HasRunningProcesses;
   }

   ///<summary>Whether <paramref name="process"/> is the program itself, or was started by it.</summary>
   public bool Contains(Process process, ProcessHandleTable holderHandles)
   {
      using var job = GetTrackingJob(holderHandles);
      return job.Contains(process);
   }

   public void DiscardTrackingJob(ProcessHandleTable holderHandles, ObsoleteHandles obsoleteHandles) => obsoleteHandles.Add(holderHandles, TrackingJob);

   ///<summary>Returns the program without its <see cref="LifetimeJob"/>, if it has one.</summary>
   public ProgramState DiscardLifetimeJob(ProcessIdentity? borrower, ObsoleteHandles obsoleteHandles)
   {
      if(LifetimeJob is {} lifetimeJob) obsoleteHandles.Add(new ProcessHandleTable(borrower!), lifetimeJob);
      return this with { LifetimeJob = null };
   }
}
