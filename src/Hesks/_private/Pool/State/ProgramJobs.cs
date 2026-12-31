using Hesks._private.Windows.Jobs;
using Hesks._private.Windows.Processes;

namespace Hesks._private.Pool.State;

///<summary>The new jobs of a program that is about to start, until they are in the handle tables of the processes that <see cref="ProgramState"/> names.</summary>
///<remarks>Each program has jobs of its own. One job for all programs of a borrowing would not do. Windows refuses to add a process that is in another job already, unless the two jobs can be nested:<br/>
/// two programs that were started by processes in different jobs, such as those of two saigents, can't be in one.</remarks>
sealed class ProgramJobs(ProgramLifetime programLifetime) : IDisposable
{
   readonly Job _trackingJob = Job.New();
   readonly Job? _lifetimeJob = programLifetime == ProgramLifetime.BoundToBorrower ? Job.NewKillOnClose() : null;

   ///<summary>Each job is to be nested in the one before it.</summary>
   public IReadOnlyList<Job> All => _lifetimeJob is null ? [_trackingJob] : [_trackingJob, _lifetimeJob];

   ///<summary>Returns null if the program is to be bound to the <paramref name="borrower"/>, and that has ended.</summary>
   public ProgramState? AddUnlessBorrowerEnded(ProcessHandleTable holderHandles, ProcessIdentity? borrower)
   {
      if(_lifetimeJob is null) return new ProgramState(holderHandles.Add(_trackingJob.Handle), LifetimeJob: null);
      return borrower is not null && new ProcessHandleTable(borrower).AddUnlessEnded(_lifetimeJob.Handle) is {} lifetimeJob
                ? new ProgramState(holderHandles.Add(_trackingJob.Handle), lifetimeJob)
                : null;
   }

   public void Dispose()
   {
      _lifetimeJob?.Dispose();
      _trackingJob.Dispose();
   }
}
