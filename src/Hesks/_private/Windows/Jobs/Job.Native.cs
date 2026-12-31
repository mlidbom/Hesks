using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Hesks._private.Windows.Jobs;

sealed partial class Job
{
   static partial class Native
   {
      public const uint KillOnClose = 0x2000;
      public const int MoreData = 234;

      public enum InformationClass
      {
         Accounting = 1,
         ProcessIds = 3,
         ExtendedLimits = 9
      }

      [StructLayout(LayoutKind.Sequential)]
      public struct Accounting
      {
         readonly long _userTime, _kernelTime, _periodUserTime, _periodKernelTime;
         readonly uint _pageFaults, _totalProcesses;
         public uint ActiveProcesses;
         readonly uint _terminatedProcesses;
      }

      [StructLayout(LayoutKind.Sequential)]
      public unsafe struct ExtendedLimits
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
      internal static partial SafeJobHandle CreateJobObject(nint attributes, nint name);

      [LibraryImport("kernel32.dll", SetLastError = true)]
      [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
      [return: MarshalAs(UnmanagedType.Bool)]
      internal static unsafe partial bool SetInformationJobObject(SafeJobHandle job, InformationClass informationClass, void* information, uint length);

      [LibraryImport("kernel32.dll", SetLastError = true)]
      [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
      [return: MarshalAs(UnmanagedType.Bool)]
      internal static unsafe partial bool QueryInformationJobObject(SafeJobHandle job, InformationClass informationClass, void* information, uint length, nint returnedLength);

      [LibraryImport("kernel32.dll", SetLastError = true)]
      [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
      [return: MarshalAs(UnmanagedType.Bool)]
      internal static partial bool IsProcessInJob(SafeProcessHandle process, SafeJobHandle job, [MarshalAs(UnmanagedType.Bool)] out bool isInJob);

      [LibraryImport("kernel32.dll", SetLastError = true)]
      [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
      [return: MarshalAs(UnmanagedType.Bool)]
      internal static partial bool AssignProcessToJobObject(SafeJobHandle job, SafeProcessHandle process);

      [LibraryImport("kernel32.dll", SetLastError = true)]
      [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
      [return: MarshalAs(UnmanagedType.Bool)]
      internal static partial bool TerminateJobObject(SafeJobHandle job, uint exitCode);
   }
}
