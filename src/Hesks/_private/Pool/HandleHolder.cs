using Hesks._private.Windows.Processes;
using Hesks._private.Windows.Processes.Creation;

namespace Hesks._private.Pool;

///<summary>A process that does nothing but hold the handles that <see cref="ProcessHandleTable.Add"/> gives it, until the user signs out.</summary>
///<remarks>
///<para>Without it, Windows would destroy each hesk when the last process that uses it ends, and the next borrower would have to create a new one.</para>
///<para>It is a command prompt that waits for input that never comes, in a console without a window. Both programs come with Windows and take about 10 MB together.</para>
///</remarks>
static class HandleHolder
{
   public static ProcessIdentity Start()
   {
      var id = WmiProcessCreator.StartHidden(CommandLine);
      return ProcessIdentity.FindRunning(id) ?? throw new InvalidOperationException($"The process that is to hold hesks open, {id}, exited as it started. Command line: {CommandLine}");
   }

   // hack: conhost.exe's --headless isn't documented. It gives a console program a console without a window. Without one, cmd.exe would exit, and with an ordinary one, the user would see it.
   static string CommandLine =>
      $"""
       "{GetSystemProgramPath("conhost.exe")}" --headless "{GetSystemProgramPath("cmd.exe")}" /d /q /k rem Holds hidden desktops open, so that they can be reused. See https://github.com/mlidbom/Hesks
       """;

   static string GetSystemProgramPath(string fileName) => Path.Combine(Environment.SystemDirectory, fileName);
}
