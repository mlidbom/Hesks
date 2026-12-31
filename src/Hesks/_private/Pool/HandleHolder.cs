using System.Globalization;
using System.Management;
using Hesks._private.Windows.Processes;

namespace Hesks._private.Pool;

///<summary>A process that does nothing but hold the handles that <see cref="ProcessHandleTable.Add"/> gives it, until the user signs out.</summary>
///<remarks>
///<para>Without it, Windows would destroy each hesk when the last process that uses it ends, and the next borrower would have to create a new one.</para>
///<para>It is a command prompt that waits for input that never comes, in a console without a window. Both programs come with Windows and take about 10 MB together.</para>
///</remarks>
static class HandleHolder
{
   const ushort Hidden = 0;

   public static ProcessIdentity Start()
   {
      using var processes = new ManagementClass("Win32_Process");
      using var startupClass = new ManagementClass("Win32_ProcessStartup");
      using var startup = startupClass.CreateInstance();
      startup["ShowWindow"] = Hidden;
      using var arguments = processes.GetMethodParameters("Create");
      arguments["CommandLine"] = HolderCommandLine;
      arguments["CurrentDirectory"] = Environment.SystemDirectory;
      arguments["ProcessStartupInformation"] = startup;

      // hack: A process that this one starts can't be relied on to outlive it. A test runner or a saigent's harness often runs programs in a job that ends all of them, and refuses to let any leave.
      // Windows Management Instrumentation starts the process for us, outside that job. That it does so isn't documented.
      using var result = processes.InvokeMethod("Create", arguments, options: null);

      var error = Convert.ToUInt32(result["ReturnValue"], CultureInfo.InvariantCulture);
      if(error != 0) throw new InvalidOperationException($"Windows Management Instrumentation could not start the process that holds hesks open. Win32_Process.Create returned {error}. Command line: {HolderCommandLine}");
      var id = Convert.ToInt32(result["ProcessId"], CultureInfo.InvariantCulture);
      return ProcessIdentity.FindRunning(id) ?? throw new InvalidOperationException($"The process that is to hold hesks open, {id}, exited as it started. Command line: {HolderCommandLine}");
   }

   // hack: conhost.exe's --headless isn't documented. It gives a console program a console without a window. Without one, cmd.exe would exit, and with an ordinary one, the user would see it.
   static string HolderCommandLine =>
      $"""
       "{SystemProgram("conhost.exe")}" --headless "{SystemProgram("cmd.exe")}" /d /q /k rem Holds hidden desktops open, so that they can be reused. See https://github.com/mlidbom/Hesks
       """;

   static string SystemProgram(string fileName) => Path.Combine(Environment.SystemDirectory, fileName);
}
