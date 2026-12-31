using System.Globalization;
using System.Management;

namespace Hesks._private.Windows.Processes.Creation;

///<summary>Has Windows Management Instrumentation start a process, so that the process outlives this one.</summary>
///<remarks>A process that this one starts can't be relied on to do that. A test runner or a saigent's harness often runs programs in a job that ends all of them, and refuses to let any leave.</remarks>
static class WmiProcessCreator
{
   ///<summary>Starts a process with its window hidden, and returns the id of the process.</summary>
   public static int StartHidden(string commandLine)
   {
      using var processes = new ManagementClass("Win32_Process");
      using var startupInformation = CreateHiddenStartupInformation();
      using var arguments = processes.GetMethodParameters("Create");
      arguments["CommandLine"] = commandLine;
      arguments["CurrentDirectory"] = Environment.SystemDirectory;
      arguments["ProcessStartupInformation"] = startupInformation;

      // hack: Windows Management Instrumentation starts the process outside the job that this process is in. That it does so isn't documented.
      using var result = processes.InvokeMethod("Create", arguments, options: null);

      var error = Convert.ToUInt32(result["ReturnValue"], CultureInfo.InvariantCulture);
      if(error != 0) throw new InvalidOperationException($"Windows Management Instrumentation could not start a process. Win32_Process.Create returned {error}. Command line: {commandLine}");
      return Convert.ToInt32(result["ProcessId"], CultureInfo.InvariantCulture);
   }

   static ManagementObject CreateHiddenStartupInformation()
   {
      using var startupClass = new ManagementClass("Win32_ProcessStartup");
      var startupInformation = startupClass.CreateInstance();
      startupInformation["ShowWindow"] = (ushort)ShowWindowCommand.Hide;
      return startupInformation;
   }
}
