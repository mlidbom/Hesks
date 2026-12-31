using System.Runtime.InteropServices;

namespace Hesks._private.Windows.Processes.Creation;

static unsafe partial class ProcessCreator
{
   static partial class Native
   {
      [Flags]
      public enum CreationFlags : uint
      {
         None = 0,
         DetachedProcess = 0x00000008,
         CreateNewProcessGroup = 0x00000200,
         CreateUnicodeEnvironment = 0x00000400,
         ExtendedStartupInfoPresent = 0x00080000,
         CreateNoWindow = 0x08000000
      }

      [Flags]
      public enum StartupFlags : uint
      {
         None = 0,
         UseShowWindow = 0x001,
         UseStandardHandles = 0x100
      }

      [StructLayout(LayoutKind.Sequential)]
      public struct StartupInfo
      {
         public uint Size;
         readonly nint _reserved;
         public char* Desktop;
         readonly nint _title;
         readonly uint _x, _y, _width, _height, _columns, _rows, _fill;
         public StartupFlags Flags;
         public ShowWindowCommand ShowWindow;
         readonly ushort _reservedSize;
         readonly nint _reservedBytes;
         public nint StandardInput, StandardOutput, StandardError;
         public void* Attributes;
      }

      [StructLayout(LayoutKind.Sequential)]
      public readonly struct CreatedProcess
      {
         public readonly nint Process, Thread;
         readonly uint _processId, _threadId;
      }

      [LibraryImport("kernel32.dll", EntryPoint = "CreateProcessW", SetLastError = true)]
      [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
      [return: MarshalAs(UnmanagedType.Bool)]
      internal static partial bool CreateProcess(char* program, char* commandLine, nint processAttributes, nint threadAttributes, [MarshalAs(UnmanagedType.Bool)] bool inheritHandles, CreationFlags flags, char* environment, char* workingDirectory, StartupInfo* startupInfo, out CreatedProcess created);

      [LibraryImport("kernel32.dll")]
      [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
      [return: MarshalAs(UnmanagedType.Bool)]
      internal static partial bool CloseHandle(nint handle);
   }
}
