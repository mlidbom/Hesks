using System.Diagnostics;
using Compze.Threading;
using Hesks._private.Windows;
using Hesks._private.Windows.ProcessCreation;

namespace Hesks._private;

///<summary>A hesk that this process has borrowed, or has opened while somebody else has borrowed it.</summary>
sealed class Hesk(HeskPool pool, Desktop desktop, Guid borrowingId, ProgramLifetime? lifetimeToApplyOnDispose) : IHesk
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
      Run(() =>
      {
         work();
         return true;
      });
   }

   public void Dispose() => _disposal.RunIfFirstCall(() =>
   {
      _isDisposed = true;
      try
      {
         if(lifetimeToApplyOnDispose is ProgramLifetime.BoundToBorrower) TerminateAllPrograms();
         if(lifetimeToApplyOnDispose is not null) pool.Release(borrowingId);
      }
      finally
      {
         desktop.Dispose();
      }
   });

   void TerminateAllPrograms()
   {
      var deadline = DateTime.UtcNow + ProgramExitTimeout;
      foreach(var programs in pool.GetTrackingJobs(borrowingId))
         using(programs)
            programs.TerminateAndWait(deadline);
   }

   public override string ToString() => Name;
}
