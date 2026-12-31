using Microsoft.Win32.SafeHandles;

namespace Hesks._private.Windows.Jobs;

///<summary>The processes that were in a <see cref="Job"/> when they were opened, so that this process can wait for them to end.</summary>
sealed class JobProcesses : IDisposable
{
   readonly IReadOnlyList<SafeProcessHandle> _processes;

   JobProcesses(IReadOnlyList<SafeProcessHandle> processes) => _processes = processes;

   ///<summary>Opens those of the processes that haven't ended.</summary>
   public static JobProcesses Open(IEnumerable<int> ids)
   {
      var processes = new List<SafeProcessHandle>();
      foreach(var id in ids)
         if(SafeProcessHandle.TryOpen(id, out var process))
            processes.Add(process);
      return new JobProcesses(processes);
   }

   public void WaitForExit(Deadline deadline)
   {
      foreach(var process in _processes)
         if(!process.TryWaitForExit(deadline.Remaining, out _))
            throw new TimeoutException($"The process {process.ProcessId} on a hesk has not ended in time.");
   }

   public void Dispose()
   {
      foreach(var process in _processes) process.Dispose();
   }
}
