using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Hesks._private.Windows.Jobs;

///<summary>A job object of Windows: processes, and all that they start.</summary>
sealed partial class Job : IDisposable
{
   const uint KillOnClose = 0x2000;
   const uint TerminationExitCode = 1;
   const int MoreData = 234;

   public Job(SafeJobHandle handle) => Handle = handle;

   public SafeJobHandle Handle { get; }

   public static Job New()
   {
      var handle = CreateJobObject(attributes: 0, name: 0);
      if(!handle.IsInvalid) return new Job(handle);
      var error = Marshal.GetLastPInvokeError();
      handle.Dispose();
      throw new Win32Exception(error, "Could not create a job.");
   }

   ///<summary>A job whose processes Windows ends when the last handle to it is closed.</summary>
   public static unsafe Job NewKillOnClose()
   {
      var job = New();
      var limits = new ExtendedLimits { Flags = KillOnClose };
      if(SetInformationJobObject(job.Handle, InformationClass.ExtendedLimits, &limits, (uint)sizeof(ExtendedLimits))) return job;
      var error = Marshal.GetLastPInvokeError();
      job.Dispose();
      throw new Win32Exception(error, "Could not make a job end its processes when it is closed.");
   }

   public unsafe bool HasRunningProcesses
   {
      get
      {
         Accounting accounting;
         return QueryInformationJobObject(Handle, InformationClass.Accounting, &accounting, (uint)sizeof(Accounting), returnedLength: 0)
                   ? accounting.ActiveProcesses > 0
                   : throw new Win32Exception(Marshal.GetLastPInvokeError(), "Could not read whether a job has running processes.");
      }
   }

   public void AssignUnlessExited(Process process)
   {
      if(AssignProcessToJobObject(Handle, process.SafeHandle)) return;
      var error = Marshal.GetLastPInvokeError();
      if(!process.HasExited) throw new Win32Exception(error, $"Could not add the process {process.Id} to a job.");
   }

   ///<summary>Ends the processes, and returns once they have ended, so that the files that they had open are closed.</summary>
   public void TerminateAndWait(DateTime deadline)
   {
      while(HasRunningProcesses) // Once more if a process was starting another one meanwhile.
      {
         var processes = OpenProcesses();
         try
         {
            if(!TerminateJobObject(Handle, TerminationExitCode)) throw new Win32Exception(Marshal.GetLastPInvokeError(), "Could not end the processes of a job.");
            foreach(var process in processes) WaitForExit(process, deadline);
         }
         finally
         {
            foreach(var process in processes) process.Dispose();
         }
         if(DateTime.UtcNow > deadline && HasRunningProcesses) throw new TimeoutException("The programs on a hesk have not ended in time.");
      }
   }

   static void WaitForExit(SafeProcessHandle process, DateTime deadline)
   {
      var remaining = deadline - DateTime.UtcNow;
      if(!process.TryWaitForExit(remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero, out _)) throw new TimeoutException($"The process {process.ProcessId} on a hesk has not ended in time.");
   }

   IReadOnlyList<SafeProcessHandle> OpenProcesses()
   {
      var processes = new List<SafeProcessHandle>();
      foreach(var id in GetProcessIds())
         if(SafeProcessHandle.TryOpen(id, out var process))
            processes.Add(process);
      return processes;
   }

   unsafe IReadOnlyList<int> GetProcessIds()
   {
      for(var capacity = 64;; capacity *= 4)
      {
         var list = new nuint[capacity + 1]; // The first element is two 32-bit counts: of the processes in the job, and of those in the list.
         fixed(nuint* start = list)
         {
            if(QueryInformationJobObject(Handle, InformationClass.ProcessIds, start, (uint)(list.Length * sizeof(nuint)), returnedLength: 0))
               return [.. list.Skip(1).Take(((int*)start)[1]).Select(it => (int)it)];
         }
         var error = Marshal.GetLastPInvokeError();
         if(error != MoreData) throw new Win32Exception(error, "Could not list the processes of a job.");
      }
   }

   public void Dispose() => Handle.Dispose();

   enum InformationClass
   {
      Accounting = 1,
      ProcessIds = 3,
      ExtendedLimits = 9
   }

   [StructLayout(LayoutKind.Sequential)]
   struct Accounting
   {
      readonly long _userTime, _kernelTime, _periodUserTime, _periodKernelTime;
      readonly uint _pageFaults, _totalProcesses;
      public uint ActiveProcesses;
      readonly uint _terminatedProcesses;
   }

   [StructLayout(LayoutKind.Sequential)]
   unsafe struct ExtendedLimits
   {
      readonly long _processTime, _jobTime;
      public uint Flags;
      readonly nuint _minimumWorkingSet, _maximumWorkingSet;
      readonly uint _activeProcesses;
      readonly nuint _affinity;
      readonly uint _priority, _scheduling;
      fixed ulong _inputAndOutput[6];
      readonly nuint _processMemory, _jobMemory, _peakProcessMemory, _peakJobMemory;
   }

   [LibraryImport("kernel32.dll", EntryPoint = "CreateJobObjectW", SetLastError = true)]
   [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
   private static partial SafeJobHandle CreateJobObject(nint attributes, nint name);

   [LibraryImport("kernel32.dll", SetLastError = true)]
   [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
   [return: MarshalAs(UnmanagedType.Bool)]
   private static unsafe partial bool SetInformationJobObject(SafeJobHandle job, InformationClass informationClass, void* information, uint length);

   [LibraryImport("kernel32.dll", SetLastError = true)]
   [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
   [return: MarshalAs(UnmanagedType.Bool)]
   private static unsafe partial bool QueryInformationJobObject(SafeJobHandle job, InformationClass informationClass, void* information, uint length, nint returnedLength);

   [LibraryImport("kernel32.dll", SetLastError = true)]
   [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
   [return: MarshalAs(UnmanagedType.Bool)]
   private static partial bool AssignProcessToJobObject(SafeJobHandle job, SafeProcessHandle process);

   [LibraryImport("kernel32.dll", SetLastError = true)]
   [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
   [return: MarshalAs(UnmanagedType.Bool)]
   private static partial bool TerminateJobObject(SafeJobHandle job, uint exitCode);
}
