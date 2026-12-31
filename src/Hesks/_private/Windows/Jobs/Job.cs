using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Hesks._private.Windows.Jobs;

///<summary>A job object of Windows: processes, and all that they start.</summary>
sealed partial class Job : IDisposable
{
   const uint TerminationExitCode = 1;

   public Job(SafeJobHandle handle) => Handle = handle;

   public SafeJobHandle Handle { get; }

   public static Job New()
   {
      var handle = Native.CreateJobObject(attributes: 0, name: 0);
      return handle.IsInvalid ? throw new Win32Exception("Could not create a job.") : new Job(handle);
   }

   ///<summary>A job whose processes Windows ends when the last handle to it is closed.</summary>
   public static Job NewKillOnClose()
   {
      var job = New();
      try
      {
         job.EnableKillOnClose();
         return job;
      }
      catch
      {
         job.Dispose();
         throw;
      }
   }

   public unsafe bool HasRunningProcesses
   {
      get
      {
         Native.Accounting accounting;
         return Native.QueryInformationJobObject(Handle, Native.InformationClass.Accounting, &accounting, (uint)sizeof(Native.Accounting), returnedLength: 0)
                   ? accounting.ActiveProcesses > 0
                   : throw new Win32Exception("Could not read whether a job has running processes.");
      }
   }

   public bool Contains(Process process) =>
      Native.IsProcessInJob(process.SafeHandle, Handle, out var isInJob) ? isInJob : throw new Win32Exception($"Could not read whether the process {process.Id} is in a job.");

   public void AssignUnlessExited(Process process)
   {
      if(Native.AssignProcessToJobObject(Handle, process.SafeHandle)) return;
      var error = Marshal.GetLastPInvokeError();
      if(!process.HasExited) throw new Win32Exception(error, $"Could not add the process {process.Id} to a job.");
   }

   ///<summary>Ends the processes in all the jobs, and returns once they have ended, so that the files that they had open are closed.</summary>
   public static void TerminateAndWait(IReadOnlyList<Job> jobs, Deadline deadline)
   {
      while(jobs.Any(it => it.HasRunningProcesses)) // Once more if a process was starting another one meanwhile.
      {
         if(deadline.HasPassed) throw new TimeoutException("The programs on a hesk have not ended in time.");
         using var processes = JobProcesses.Open(jobs.SelectMany(it => it.GetProcessIds()));
         foreach(var job in jobs) job.Terminate();
         processes.WaitForExit(deadline);
      }
   }

   public void Dispose() => Handle.Dispose();

   void Terminate()
   {
      if(!Native.TerminateJobObject(Handle, TerminationExitCode)) throw new Win32Exception("Could not end the processes of a job.");
   }

   unsafe void EnableKillOnClose()
   {
      var limits = new Native.ExtendedLimits { Flags = Native.KillOnClose };
      if(!Native.SetInformationJobObject(Handle, Native.InformationClass.ExtendedLimits, &limits, (uint)sizeof(Native.ExtendedLimits)))
         throw new Win32Exception("Could not make a job end its processes when it is closed.");
   }

   IReadOnlyList<int> GetProcessIds()
   {
      for(var capacity = 64;; capacity *= 4)
         if(FindProcessIds(capacity) is {} ids)
            return ids;
   }

   ///<summary>Returns null if the job has more processes than <paramref name="capacity"/>.</summary>
   unsafe IReadOnlyList<int>? FindProcessIds(int capacity)
   {
      var list = new nuint[capacity + 1]; // The first element is two 32-bit counts: of the processes in the job, and of those in the list.
      fixed(nuint* start = list)
      {
         if(Native.QueryInformationJobObject(Handle, Native.InformationClass.ProcessIds, start, (uint)(list.Length * sizeof(nuint)), returnedLength: 0))
            return [.. list.Skip(1).Take(((int*)start)[1]).Select(it => (int)it)];
      }
      var error = Marshal.GetLastPInvokeError();
      return error == Native.MoreData ? null : throw new Win32Exception(error, "Could not list the processes of a job.");
   }
}
