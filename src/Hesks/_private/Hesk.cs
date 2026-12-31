using System.Diagnostics;
using Compze;
using Compze.Threading;
using Hesks._private.Pool;
using Hesks._private.Windows.Desktops;
using Hesks._private.Windows.Jobs;
using Hesks._private.Windows.Processes.Creation;

namespace Hesks._private;

///<summary>What a <see cref="BorrowedHesk"/> and an <see cref="OpenedHesk"/> have in common.</summary>
abstract class Hesk(HeskPool pool, Desktop desktop, Guid borrowingId) : IHesk
{
   static readonly TimeSpan ProgramExitTimeout = TimeSpan.FromSeconds(30);

   readonly RunOnce _disposal = new();
   volatile bool _isDisposed;

   public string Name => desktop.Name;

   public Process Start(ProcessStartInfo startInfo)
   {
      ObjectDisposedException.ThrowIf(_isDisposed, this);
      ArgumentNullException.ThrowIfNull(startInfo);
      return pool.AddProgram(Name, borrowingId, jobs => ProcessCreator.Start(startInfo, desktop, jobs));
   }

   public void Add(Process process)
   {
      ObjectDisposedException.ThrowIf(_isDisposed, this);
      ArgumentNullException.ThrowIfNull(process);
      pool.AddProgram(Name, borrowingId, jobs =>
      {
         foreach(var job in jobs) job.AssignUnlessExited(process);
         return process;
      });
   }

   public void EndAllPrograms()
   {
      ObjectDisposedException.ThrowIf(_isDisposed, this);
      TerminateAllPrograms();
   }

   public T Run<T>(Func<T> work)
   {
      ObjectDisposedException.ThrowIf(_isDisposed, this);
      ArgumentNullException.ThrowIfNull(work);
      return desktop.Run(work);
   }

   public void Run(Action work)
   {
      ArgumentNullException.ThrowIfNull(work);
      Run(work.ToFunc());
   }

   public void Dispose() => _disposal.RunIfFirstCall(() =>
   {
      _isDisposed = true;
      using(desktop) EndUse();
   });

   ///<summary>Does what this process must do with the hesk and the programs on it when it is done with them.</summary>
   protected abstract void EndUse();

   ///<summary>What <see cref="TerminateAllPrograms"/> is to end when the borrowing isn't in the <see cref="HeskPool"/> any more.</summary>
   protected abstract IReadOnlyList<Job> GetTrackingJobsOfMissingBorrowing();

   protected void TerminateAllPrograms()
   {
      //review: Terminates each program only once the one before it has ended. If one doesn't end in time, those after it are left running. Terminating all before waiting for any would avoid that.
      var deadline = new Deadline(ProgramExitTimeout);
      foreach(var program in pool.FindTrackingJobs(borrowingId) ?? GetTrackingJobsOfMissingBorrowing())
         using(program)
            program.TerminateAndWait(deadline);
   }

   protected void Release() => pool.Release(borrowingId);

   public override string ToString() => Name;
}
