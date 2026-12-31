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

   public ProgramState AddTo(ProcessHandleTable holderHandles, ProcessIdentity? borrower) =>
      new(holderHandles.Add(_trackingJob.Handle), _lifetimeJob is null ? null : new ProcessHandleTable(borrower!).Add(_lifetimeJob.Handle));

   public void Dispose()
   {
      _lifetimeJob?.Dispose();
      _trackingJob.Dispose();
   }
}
