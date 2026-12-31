using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Hesks._private.Windows.Desktops;
using Hesks._private.Windows.Jobs;

namespace Hesks._private.Windows.Processes.Creation;

///<summary>Starts a process on another desktop than that of this process, which <see cref="Process.Start(ProcessStartInfo)"/> can't.</summary>
///<remarks>.NET prepares the command line, the environment and the redirected streams. Only the creation of the process itself is done here, with the same flags that .NET uses.</remarks>
static unsafe partial class ProcessCreator
{
   const uint CreateNewProcessGroup = 0x00000200, CreateNoWindow = 0x08000000, CreateUnicodeEnvironment = 0x00000400, DetachedProcess = 0x00000008, ExtendedStartupInfoPresent = 0x00080000;
   const uint UseShowWindow = 0x001, UseStandardHandles = 0x100;

   ///<summary>The process is in the <paramref name="jobs"/> from the moment it exists. Each job is nested in the one before it.</summary>
   public static Process Start(ProcessStartInfo startInfo, Desktop desktop, IReadOnlyList<Job> jobs)
   {
      ThrowIfNotSupported(startInfo);
      return WindowsProcessStartArguments.Start(startInfo, it => Create(it, desktop, jobs));
   }

   static void ThrowIfNotSupported(ProcessStartInfo startInfo)
   {
      if(!string.IsNullOrEmpty(startInfo.UserName)) Throw(nameof(ProcessStartInfo.UserName));
      if(startInfo.StartSuspended) Throw(nameof(ProcessStartInfo.StartSuspended));
      if(startInfo.InheritedHandles is { Count: > 0 }) Throw(nameof(ProcessStartInfo.InheritedHandles));
      if(startInfo.KillOnParentExit) Throw(nameof(ProcessStartInfo.KillOnParentExit));

      static void Throw(string property) => throw new NotSupportedException($"A program can't be started on a hesk with {nameof(ProcessStartInfo)}.{property}.");
   }

   static nint Create(WindowsProcessStartArguments arguments, Desktop desktop, IReadOnlyList<Job> jobs)
   {
      var startInfo = arguments.ProcessStartInfo;
      using var attributes = new ProcessAttributes([arguments.StandardInput, arguments.StandardOutput, arguments.StandardError], jobs);
      fixed(char* desktopName = desktop.QualifiedName)
      fixed(char* workingDirectory = startInfo.WorkingDirectory is "" ? null : startInfo.WorkingDirectory)
      {
         var startupInfo = new StartupInfo
                           {
                              Size = (uint)sizeof(StartupInfo),
                              Desktop = desktopName,
                              Flags = UseShowWindow | (attributes.HasInheritedHandles ? UseStandardHandles : 0),
                              ShowWindow = GetShowWindowCommand(startInfo.WindowStyle),
                              StandardInput = arguments.StandardInput,
                              StandardOutput = arguments.StandardOutput,
                              StandardError = arguments.StandardError,
                              Attributes = attributes.List
                           };
         if(!CreateProcess(program: null, arguments.Arguments, processAttributes: 0, threadAttributes: 0, attributes.HasInheritedHandles, GetCreationFlags(arguments), arguments.EnvironmentVariables, workingDirectory, &startupInfo, out var created))
            throw CreateException(Marshal.GetLastPInvokeError(), startInfo, desktop);
         CloseHandle(created.Thread);
         return created.Process;
      }
   }

   static uint GetCreationFlags(WindowsProcessStartArguments arguments) =>
      ExtendedStartupInfoPresent
      | (arguments.EnvironmentVariables is null ? 0 : CreateUnicodeEnvironment)
      | (arguments.ProcessStartInfo.CreateNoWindow ? CreateNoWindow : 0)
      | (arguments.ProcessStartInfo.CreateNewProcessGroup ? CreateNewProcessGroup : 0)
      | (arguments.ProcessStartInfo.StartDetached ? DetachedProcess : 0);

   static ShowWindowCommand GetShowWindowCommand(ProcessWindowStyle style) => style switch
   {
      ProcessWindowStyle.Hidden    => ShowWindowCommand.Hide,
      ProcessWindowStyle.Minimized => ShowWindowCommand.ShowMinimized,
      ProcessWindowStyle.Maximized => ShowWindowCommand.ShowMaximized,
      _                            => ShowWindowCommand.ShowNormal
   };

   static Win32Exception CreateException(int error, ProcessStartInfo startInfo, Desktop desktop)
   {
      var workingDirectory = startInfo.WorkingDirectory is "" ? Environment.CurrentDirectory : startInfo.WorkingDirectory;
      return new Win32Exception(error, $"Could not start {startInfo.FileName} on the desktop {desktop.Name} with the working directory {workingDirectory}: {Marshal.GetPInvokeErrorMessage(error)}");
   }

   [StructLayout(LayoutKind.Sequential)]
   struct StartupInfo
   {
      public uint Size;
      readonly nint _reserved;
      public char* Desktop;
      readonly nint _title;
      readonly uint _x, _y, _width, _height, _columns, _rows, _fill;
      public uint Flags;
      public ShowWindowCommand ShowWindow;
      readonly ushort _reservedSize;
      readonly nint _reservedBytes;
      public nint StandardInput, StandardOutput, StandardError;
      public void* Attributes;
   }

   [StructLayout(LayoutKind.Sequential)]
   readonly struct CreatedProcess
   {
      public readonly nint Process, Thread;
      readonly uint _processId, _threadId;
   }

   [LibraryImport("kernel32.dll", EntryPoint = "CreateProcessW", SetLastError = true)]
   [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
   [return: MarshalAs(UnmanagedType.Bool)]
   private static partial bool CreateProcess(char* program, char* commandLine, nint processAttributes, nint threadAttributes, [MarshalAs(UnmanagedType.Bool)] bool inheritHandles, uint flags, char* environment, char* workingDirectory, StartupInfo* startupInfo, out CreatedProcess created);

   [LibraryImport("kernel32.dll")]
   [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
   [return: MarshalAs(UnmanagedType.Bool)]
   private static partial bool CloseHandle(nint handle);
}
