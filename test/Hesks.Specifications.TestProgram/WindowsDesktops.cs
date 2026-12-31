using System.ComponentModel;
using System.Runtime.InteropServices;

namespace Hesks.Specifications.TestProgram;

///<summary>What the specifications ask Windows about desktops, without using Hesks.</summary>
public static unsafe partial class WindowsDesktops
{
   public static string GetCurrentThreadsDesktopName()
   {
      const int nameIndex = 2, maxLength = 256;
      var name = stackalloc char[maxLength];
      return GetUserObjectInformation(GetThreadDesktop(GetCurrentThreadId()), nameIndex, name, maxLength * sizeof(char), 0) ? new string(name) : throw new Win32Exception();
   }

   public static bool Exists(string desktopName)
   {
      var desktop = OpenDesktop(desktopName, 0, false, 1);
      if(desktop == 0) return false;
      CloseDesktop(desktop);
      return true;
   }

   ///<summary>Whether a window with the title is on the desktop of the calling thread.</summary>
   public static bool HasWindow(string title) => FindWindow(null, title) != 0;

   public static void ShowMessageBox(string title) => _ = MessageBox(0, title, title, 0);

   [LibraryImport("user32.dll")] [DefaultDllImportSearchPaths(DllImportSearchPath.System32)] private static partial nint GetThreadDesktop(uint threadId);
   [LibraryImport("kernel32.dll")] [DefaultDllImportSearchPaths(DllImportSearchPath.System32)] private static partial uint GetCurrentThreadId();

   [LibraryImport("user32.dll", EntryPoint = "GetUserObjectInformationW", SetLastError = true)] [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
   [return: MarshalAs(UnmanagedType.Bool)]
   private static partial bool GetUserObjectInformation(nint userObject, int index, void* information, uint length, nint neededLength);

   [LibraryImport("user32.dll", EntryPoint = "OpenDesktopW", StringMarshalling = StringMarshalling.Utf16)] [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
   private static partial nint OpenDesktop(string name, uint flags, [MarshalAs(UnmanagedType.Bool)] bool inheritHandle, uint access);

   [LibraryImport("user32.dll")] [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
   [return: MarshalAs(UnmanagedType.Bool)]
   private static partial bool CloseDesktop(nint desktop);

   [LibraryImport("user32.dll", EntryPoint = "FindWindowW", StringMarshalling = StringMarshalling.Utf16)] [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
   private static partial nint FindWindow(string? className, string title);

   [LibraryImport("user32.dll", EntryPoint = "MessageBoxW", StringMarshalling = StringMarshalling.Utf16)] [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
   private static partial int MessageBox(nint owner, string text, string title, uint type);
}
