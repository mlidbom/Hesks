using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text.Json.Serialization;
using Microsoft.Win32.SafeHandles;

namespace Hesks._private.Windows.Processes;

///<summary>A process, told apart from later ones to which Windows gives the same id by when it was created.</summary>
sealed partial record ProcessIdentity(int Id, long CreationTime)
{
   const int AccessDenied = 5, InvalidParameter = 87;
   const uint DuplicateHandleAccess = 0x0040, QueryLimitedInformationAccess = 0x1000, SynchronizeAccess = 0x00100000;
   const uint WaitTimeout = 0x102;

   public static ProcessIdentity Current { get; } = FindRunning(Environment.ProcessId)!;

   ///<summary>The process that has the id now, or null if none has.</summary>
   public static ProcessIdentity? FindRunning(int id)
   {
      using var process = OpenRunning(id);
      return process is null ? null : new ProcessIdentity(id, GetCreationTime(process));
   }

   [JsonIgnore] // It is true only now, and reading it opens the process.
   public bool IsRunning
   {
      get
      {
         using var process = FindHandle();
         return process is not null;
      }
   }

   ///<summary>A handle that lets this process duplicate handles from and to the process, or null once the process has ended.</summary>
   public SafeProcessHandle? FindHandle()
   {
      var process = OpenRunning(Id);
      if(process is null || GetCreationTime(process) == CreationTime) return process;
      process.Dispose();
      return null;
   }

   static SafeProcessHandle? OpenRunning(int id)
   {
      var process = OpenProcess(DuplicateHandleAccess | QueryLimitedInformationAccess | SynchronizeAccess, inheritHandle: false, id);
      if(process.IsInvalid)
      {
         var error = Marshal.GetLastPInvokeError();
         process.Dispose();
         return error switch
         {
            InvalidParameter => null, // No process has the id.
            AccessDenied     => null, // Another user's process, to which Windows has given the id since.
            _                => throw new Win32Exception(error, $"Could not open the process {id}.")
         };
      }
      if(!HasExited(process)) return process;
      process.Dispose();
      return null;
   }

   static bool HasExited(SafeProcessHandle process) => WaitForSingleObject(process, milliseconds: 0) != WaitTimeout;

   static long GetCreationTime(SafeProcessHandle process) =>
      GetProcessTimes(process, out var creationTime, out _, out _, out _) ? creationTime : throw new Win32Exception();

   [LibraryImport("kernel32.dll", SetLastError = true)]
   [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
   private static partial SafeProcessHandle OpenProcess(uint access, [MarshalAs(UnmanagedType.Bool)] bool inheritHandle, int processId);

   [LibraryImport("kernel32.dll")]
   [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
   private static partial uint WaitForSingleObject(SafeProcessHandle process, uint milliseconds);

   [LibraryImport("kernel32.dll", SetLastError = true)]
   [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
   [return: MarshalAs(UnmanagedType.Bool)]
   private static partial bool GetProcessTimes(SafeProcessHandle process, out long creationTime, out long exitTime, out long kernelTime, out long userTime);
}
