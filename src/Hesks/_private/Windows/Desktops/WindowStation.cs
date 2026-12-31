using System.ComponentModel;
using System.Runtime.InteropServices;

namespace Hesks._private.Windows.Desktops;

///<summary>What Windows groups desktops in: <c>WinSta0</c> for a user who has signed in, and others for services.</summary>
static partial class WindowStation
{
   const int Name = 2;

   public static string CurrentName { get; } = GetCurrentName();

   static unsafe string GetCurrentName()
   {
      const int maxLength = 256;
      var name = stackalloc char[maxLength];
      return GetUserObjectInformation(GetProcessWindowStation(), Name, name, maxLength * sizeof(char), neededLength: 0)
                ? new string(name)
                : throw new Win32Exception(Marshal.GetLastPInvokeError(), "Could not read the name of the window station of this process.");
   }

   [LibraryImport("user32.dll")]
   [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
   private static partial nint GetProcessWindowStation();

   [LibraryImport("user32.dll", EntryPoint = "GetUserObjectInformationW", SetLastError = true)]
   [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
   [return: MarshalAs(UnmanagedType.Bool)]
   private static unsafe partial bool GetUserObjectInformation(nint userObject, int index, void* information, uint length, nint neededLength);
}
