using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Hesks._private.Windows.Jobs;

sealed partial class SafeJobHandle() : SafeHandleZeroOrMinusOneIsInvalid(ownsHandle: true)
{
   protected override bool ReleaseHandle() => CloseHandle(handle);

   [LibraryImport("kernel32.dll")]
   [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
   [return: MarshalAs(UnmanagedType.Bool)]
   private static partial bool CloseHandle(nint handle);
}
