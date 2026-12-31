using Hesks._private.Windows.Jobs;
using Hesks._private.Windows.Processes;

namespace Hesks._private.Pool.State;

///<summary>The jobs of a program on a hesk, which contain all that the program starts too. Each is a handle in another process, as its value there.</summary>
///<param name="TrackingJob">In the <see cref="HandleHolder"/>. Tells whether anything of the program still runs, whatever has become of the processes that started it.</param>
///<param name="LifetimeJob">In the borrower, and nowhere else, so that Windows ends the program when the borrower exits or crashes.<br/>
/// Null for <see cref="ProgramLifetime.Independent"/>, and once the borrower has released the hesk.</param>
sealed record ProgramJobHandles(long TrackingJob, long? LifetimeJob)
{
   public Job GetTrackingJob(ProcessHandleTable holder) => new(holder.Duplicate<SafeJobHandle>(TrackingJob));

   public bool HasRunningProcesses(ProcessHandleTable holder)
   {
      using var job = GetTrackingJob(holder);
      return job.HasRunningProcesses;
   }
}
