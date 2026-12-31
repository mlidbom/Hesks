namespace Hesks.Specifications.TestProgram;

///<summary>The first argument of the test program.</summary>
public static class Commands
{
   ///<summary>Writes a <see cref="ProgramDescription"/> as JSON.</summary>
   public const string DescribeItself = "describe-itself";

   ///<summary>Writes its input to its output, and something to its error stream. Exits with the exit code 42.</summary>
   public const string Echo = "echo";

   ///<summary>Runs until it is ended.</summary>
   public const string Sleep = "sleep";

   ///<summary>Shows a window with the title in the next argument until it is ended.</summary>
   public const string ShowWindow = "show-window";

   ///<summary>Writes the id of the child process.</summary>
   public const string StartSleepingChildAndExit = "start-sleeping-child-and-exit";

   ///<summary>Borrows a hesk with the <see cref="ProgramLifetime"/> in the next argument, writes a <see cref="BorrowedHesk"/> as JSON, and runs until its input is closed.</summary>
   public const string BorrowHeskAndStartSleepingProgram = "borrow-hesk-and-start-sleeping-program";
}
