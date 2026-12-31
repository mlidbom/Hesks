using System.ComponentModel;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Hesks._private.Windows.Processes;

///<summary>The handle table of a process: the handles that it has open. Each is identified by its value there.</summary>
///<remarks>A process needs no code of its own for others to add handles to its table.</remarks>
sealed partial class ProcessHandleTable(ProcessIdentity process)
{
   const uint CloseSource = 0x1, SameAccess = 0x2;
   const int AccessDenied = 5;

   ///<summary>Gives the process a handle of its own to what <paramref name="handle"/> is a handle to, and returns its value there.</summary>
   public long Add(SafeHandle handle) => AddUnlessEnded(handle) ?? throw CreateEndedException();

   ///<summary>Does as <see cref="Add"/>, but returns null if the process has ended.</summary>
   public long? AddUnlessEnded(SafeHandle handle)
   {
      using var target = process.FindHandle();
      if(target is null) return null;
      using var current = GetCurrentProcess();
      if(DuplicateHandle(current, handle, target, out var added, access: 0, inheritHandle: false, SameAccess)) return added;
      var error = Marshal.GetLastPInvokeError();
      return error == AccessDenied // The target gives the access that this requires, so Windows refuses only because the process is ending.
                ? null
                : throw new Win32Exception(error, $"Could not give the process {process.Id} a handle.");
   }

   ///<summary>A handle of this process to what the handle in the process is a handle to.</summary>
   public THandle Duplicate<THandle>(long handle) where THandle : SafeHandle, new()
   {
      using var source = GetProcess();
      using var current = GetCurrentProcess();
      if(!DuplicateHandle(source, (nint)handle, current, out var duplicate, access: 0, inheritHandle: false, SameAccess))
         throw new Win32Exception($"Could not duplicate a handle of the process {process.Id}.");
      var result = new THandle();
      Marshal.InitHandle(result, duplicate);
      return result;
   }

   ///<summary>Closes the handle in the process. Does nothing once the process has ended, because Windows closes its handles then.</summary>
   public void Close(long handle)
   {
      using var source = process.FindHandle();
      if(source is null) return;
      if(!DuplicateHandle(source, (nint)handle, targetProcess: 0, target: 0, access: 0, inheritHandle: false, CloseSource))
         throw new Win32Exception($"Could not close a handle of the process {process.Id}.");
   }

   SafeProcessHandle GetProcess() => process.FindHandle() ?? throw CreateEndedException();

   InvalidOperationException CreateEndedException() => new($"The process {process.Id} has ended.");

   static SafeProcessHandle GetCurrentProcess() => new(GetCurrentProcessHandle(), ownsHandle: false);

   [LibraryImport("kernel32.dll", EntryPoint = "GetCurrentProcess")]
   [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
   private static partial nint GetCurrentProcessHandle();

   [LibraryImport("kernel32.dll", SetLastError = true)]
   [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
   [return: MarshalAs(UnmanagedType.Bool)]
   private static partial bool DuplicateHandle(SafeProcessHandle sourceProcess, SafeHandle source, SafeProcessHandle targetProcess, out nint target, uint access, [MarshalAs(UnmanagedType.Bool)] bool inheritHandle, uint options);

   [LibraryImport("kernel32.dll", SetLastError = true)]
   [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
   [return: MarshalAs(UnmanagedType.Bool)]
   private static partial bool DuplicateHandle(SafeProcessHandle sourceProcess, nint source, SafeProcessHandle targetProcess, out nint target, uint access, [MarshalAs(UnmanagedType.Bool)] bool inheritHandle, uint options);

   [LibraryImport("kernel32.dll", SetLastError = true)]
   [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
   [return: MarshalAs(UnmanagedType.Bool)]
   private static partial bool DuplicateHandle(SafeProcessHandle sourceProcess, nint source, nint targetProcess, nint target, uint access, [MarshalAs(UnmanagedType.Bool)] bool inheritHandle, uint options);
}
