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
         var startupInfo = new Native.StartupInfo
                           {
                              Size = (uint)sizeof(Native.StartupInfo),
                              Desktop = desktopName,
                              Flags = Native.StartupFlags.UseShowWindow | (attributes.HasInheritedHandles ? Native.StartupFlags.UseStandardHandles : Native.StartupFlags.None),
                              ShowWindow = GetShowWindowCommand(startInfo.WindowStyle),
                              StandardInput = arguments.StandardInput,
                              StandardOutput = arguments.StandardOutput,
                              StandardError = arguments.StandardError,
                              Attributes = attributes.List
                           };
         if(!Native.CreateProcess(program: null, arguments.Arguments, processAttributes: 0, threadAttributes: 0, attributes.HasInheritedHandles, GetCreationFlags(arguments), arguments.EnvironmentVariables, workingDirectory, &startupInfo, out var created))
            throw CreateException(Marshal.GetLastPInvokeError(), startInfo, desktop);
         Native.CloseHandle(created.Thread);
         return created.Process;
      }
   }

   static Native.CreationFlags GetCreationFlags(WindowsProcessStartArguments arguments)
   {
      return Native.CreationFlags.ExtendedStartupInfoPresent
           | If(arguments.EnvironmentVariables is not null, Native.CreationFlags.CreateUnicodeEnvironment)
           | If(arguments.ProcessStartInfo.CreateNoWindow, Native.CreationFlags.CreateNoWindow)
           | If(arguments.ProcessStartInfo.CreateNewProcessGroup, Native.CreationFlags.CreateNewProcessGroup)
           | If(arguments.ProcessStartInfo.StartDetached, Native.CreationFlags.DetachedProcess);

      static Native.CreationFlags If(bool condition, Native.CreationFlags flag) => condition ? flag : Native.CreationFlags.None;
   }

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
}
