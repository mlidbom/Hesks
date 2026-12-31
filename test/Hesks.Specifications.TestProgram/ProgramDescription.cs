namespace Hesks.Specifications.TestProgram;

///<summary>What a program can tell about how it was started.</summary>
public sealed record ProgramDescription(string Desktop, IReadOnlyList<string> Arguments, string WorkingDirectory, string? EnvironmentVariable)
{
   public const string EnvironmentVariableName = "HESKS_SPECIFICATION";

   public static ProgramDescription OfThisProgram() =>
      new(WindowsDesktops.GetCurrentThreadsDesktopName(), [.. Environment.GetCommandLineArgs().Skip(1)], Environment.CurrentDirectory, Environment.GetEnvironmentVariable(EnvironmentVariableName));
}
