using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Hesks._private.Windows.Desktops;

sealed partial class SafeDesktopHandle() : SafeHandleZeroOrMinusOneIsInvalid(ownsHandle: true)
{
   protected override bool ReleaseHandle() => CloseDesktop(handle);

   [LibraryImport("user32.dll")]
   [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
   [return: MarshalAs(UnmanagedType.Bool)]
   private static partial bool CloseDesktop(nint desktop);
}
