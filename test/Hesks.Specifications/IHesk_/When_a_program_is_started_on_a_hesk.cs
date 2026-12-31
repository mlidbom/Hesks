using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using Compze.Must;
using Compze.xUnitBDD;
using Hesks.Specifications.TestProgram;
using static Compze.Must.MustActions;

namespace Hesks.Specifications.IHesk_;

public class When_a_program_is_started_on_a_hesk : HeskSpecification
{
   readonly IHesk _hesk;

   public When_a_program_is_started_on_a_hesk() => _hesk = Borrow();

   public class with_arguments_an_environment_variable_and_a_working_directory : When_a_program_is_started_on_a_hesk
   {
      static readonly string[] TrickyArguments = ["with space", "with \"quotes\"", @"ends with backslash\", "", "日本語"];

      readonly ProgramDescription _description;

      public with_arguments_an_environment_variable_and_a_working_directory()
      {
         var startInfo = TestProgramWithOutput([Commands.DescribeItself, .. TrickyArguments]);
         startInfo.Environment[ProgramDescription.EnvironmentVariableName] = "å value";
         startInfo.WorkingDirectory = Environment.SystemDirectory;
         _description = RunOn<ProgramDescription>(_hesk, startInfo);
      }

      [XF] public void it_runs_on_the_desktop_of_the_hesk() => _description.Desktop.Must().Be(_hesk.Name);
      [XF] public void it_gets_the_arguments() => _description.Arguments.Must().SequenceEqual([Commands.DescribeItself, .. TrickyArguments]);
      [XF] public void it_gets_the_environment_variable() => _description.EnvironmentVariable.Must().Be("å value");
      [XF] public void it_runs_in_the_working_directory() => _description.WorkingDirectory.Must().Be(Environment.SystemDirectory);
   }

   public class with_all_streams_redirected : When_a_program_is_started_on_a_hesk
   {
      readonly Process _process;

      public with_all_streams_redirected()
      {
         var startInfo = TestProgramWithOutput(Commands.Echo);
         startInfo.RedirectStandardInput = true;
         startInfo.RedirectStandardError = true;
         _process = DisposeWithSpecification(_hesk.Start(startInfo));
         _process.StandardInput.Write("something");
         _process.StandardInput.Close();
      }

      [XF] public void its_input_can_be_written_and_its_output_read() => _process.StandardOutput.ReadToEnd().Must().Be("output: something\r\n");
      [XF] public void its_error_stream_can_be_read() => _process.StandardError.ReadToEnd().Must().Be("error\r\n");

      [XF] public void its_exit_code_can_be_read()
      {
         _process.WaitForExit(Timeout).Must().BeTrue();
         _process.ExitCode.Must().Be(42);
      }
   }

   public class that_shows_a_window : When_a_program_is_started_on_a_hesk
   {
      readonly string _title = $"Hesks {Guid.NewGuid()}";

      public that_shows_a_window()
      {
         DisposeWithSpecification(_hesk.Start(TestProgram(Commands.ShowWindow, _title)));
         SpinWait.SpinUntil(() => _hesk.Run(() => WindowsDesktops.HasWindow(_title)), Timeout).Must().BeTrue();
      }

      [XF] public void code_on_the_desktop_of_the_borrower_does_not_find_the_window() => WindowsDesktops.HasWindow(_title).Must().BeFalse();
   }

   public class that_starts_another_and_exits : When_a_program_is_started_on_a_hesk
   {
      readonly Process _child;

      public that_starts_another_and_exits()
      {
         using var process = _hesk.Start(TestProgramWithOutput(Commands.StartSleepingChildAndExit));
         _child = FindProcess(int.Parse(process.StandardOutput.ReadLine()!, CultureInfo.InvariantCulture));
         process.WaitForExit(Timeout).Must().BeTrue();
      }

      [XF] public void ending_all_programs_ends_the_other_one_too()
      {
         _hesk.EndAllPrograms();
         _child.HasExited.Must().BeTrue();
      }
   }

   public class and_all_programs_on_the_hesk_are_ended : When_a_program_is_started_on_a_hesk
   {
      readonly Process _first, _second;

      public and_all_programs_on_the_hesk_are_ended()
      {
         _first = DisposeWithSpecification(_hesk.Start(TestProgram(Commands.Sleep)));
         _second = DisposeWithSpecification(_hesk.Start(TestProgram(Commands.Sleep)));
         _hesk.EndAllPrograms();
      }

      [XF] public void the_first_has_ended() => _first.HasExited.Must().BeTrue();
      [XF] public void the_second_has_ended() => _second.HasExited.Must().BeTrue();
      [XF] public void another_can_be_started() => RunOn<ProgramDescription>(_hesk, TestProgramWithOutput(Commands.DescribeItself)).Desktop.Must().Be(_hesk.Name);
   }

   [XF] public void one_that_does_not_exist_throws_a_Win32Exception_that_names_it() =>
      Invoking(() => _hesk.Start(new ProcessStartInfo("no-such-program.exe"))).Must().Throw<Win32Exception>().Which.Message.Must().Contain("no-such-program.exe");

   [XF] public void with_the_shell_it_is_refused() => Invoking(() => _hesk.Start(new ProcessStartInfo("cmd.exe") { UseShellExecute = true })).Must().Throw<InvalidOperationException>();
   [XF] public void as_another_user_it_is_refused() => Invoking(() => _hesk.Start(new ProcessStartInfo("cmd.exe") { UserName = "somebody" })).Must().Throw<NotSupportedException>();
   [XF] public void suspended_it_is_refused() => Invoking(() => _hesk.Start(new ProcessStartInfo("cmd.exe") { StartSuspended = true })).Must().Throw<NotSupportedException>();
   [XF] public void to_be_killed_with_its_parent_it_is_refused() => Invoking(() => _hesk.Start(new ProcessStartInfo("cmd.exe") { KillOnParentExit = true })).Must().Throw<NotSupportedException>();
   [XF] public void with_more_inherited_handles_it_is_refused() => Invoking(() => _hesk.Start(new ProcessStartInfo("cmd.exe") { InheritedHandles = [Process.GetCurrentProcess().SafeHandle] })).Must().Throw<NotSupportedException>();
}
