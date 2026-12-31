using System.Diagnostics;
using System.Globalization;
using Compze.Must;
using Compze.xUnitBDD;
using Hesks.Specifications.TestProgram;
using static Compze.Must.MustActions;

namespace Hesks.Specifications.IHesk_;

public class When_a_hesk_is_opened_by_a_program_on_it : HeskSpecification
{
   readonly Process _borrower, _programOfTheBorrower;
   readonly BorrowedHesk _hesk;
   readonly IHesk _opened;

   public When_a_hesk_is_opened_by_a_program_on_it()
   {
      (_borrower, _hesk, _programOfTheBorrower) = StartOtherBorrower(ProgramLifetime.BoundToBorrower);
      _opened = DisposeWithSpecification(IHesk.Open(_programOfTheBorrower));
   }

   [XF] public void it_is_the_hesk_that_the_borrower_borrowed() => _opened.Name.Must().Be(_hesk.Name);

   [XF] public void code_runs_on_the_same_desktop() => _opened.Run(WindowsDesktops.GetCurrentThreadDesktopName).Must().Be(_opened.Name);
   [XF] public void programs_start_on_the_same_desktop() => RunOn<ProgramDescription>(_opened, TestProgramWithOutput(Commands.DescribeItself)).Desktop.Must().Be(_opened.Name);

   [XF] public void ending_all_programs_ends_those_of_the_borrower()
   {
      _opened.EndAllPrograms();
      _programOfTheBorrower.HasExited.Must().BeTrue();
   }

   public class and_disposed : When_a_hesk_is_opened_by_a_program_on_it
   {
      public and_disposed() => _opened.Dispose();

      [XF] public void the_programs_of_the_borrower_still_run() => _programOfTheBorrower.HasExited.Must().BeFalse();
      [XF] public void the_hesk_is_still_borrowed() => GetHeskName(_programOfTheBorrower).Must().Be(_hesk.Name);
   }

   public class and_the_borrower_crashes : When_a_hesk_is_opened_by_a_program_on_it
   {
      readonly Process _program;

      public and_the_borrower_crashes()
      {
         _program = EndWithSpecification(_opened.Start(TestProgram(Commands.Sleep)));
         _borrower.Kill();
      }

      [XF] public void a_program_that_was_started_through_the_opened_one_ends() => _program.WaitForExit(Timeout).Must().BeTrue();

      [XF] public void starting_another_one_throws_a_HeskNotBorrowedException()
      {
         _borrower.WaitForExit(Timeout).Must().BeTrue();
         _program.WaitForExit(Timeout).Must().BeTrue();
         _programOfTheBorrower.WaitForExit(Timeout).Must().BeTrue();
         Invoking(() => _opened.Start(TestProgram(Commands.Sleep))).Must().Throw<HeskNotBorrowedException>().Which.Message.Must().Contain(_opened.Name);
      }
   }

   ///<summary>The borrower can end at any moment while a program is being started.</summary>
   [XF] public void starting_programs_while_the_borrower_crashes_throws_nothing_but_a_HeskNotBorrowedException()
   {
      _borrower.Kill();
      Invoking(() => SpinWait.SpinUntil(() =>
      {
         EndWithSpecification(_opened.Start(TestProgram(Commands.Sleep)));
         return false;
      }, Timeout)).Must().Throw<HeskNotBorrowedException>();
   }

   [XF] public void a_program_that_a_program_on_the_hesk_started_opens_the_same_hesk()
   {
      using var starter = _opened.Start(TestProgramWithOutput(Commands.StartSleepingChildAndExit));
      var child = FindProcess(int.Parse(starter.StandardOutput.ReadLine()!, CultureInfo.InvariantCulture));
      GetHeskName(child).Must().Be(_hesk.Name);
   }

   [XF] public void a_program_that_has_exited_throws_a_HeskNotBorrowedException_that_says_so_also_while_the_hesk_is_borrowed()
   {
      using var exited = _opened.Start(TestProgramWithOutput(Commands.DescribeItself));
      exited.WaitForExit(Timeout).Must().BeTrue();
      Invoking(() => IHesk.Open(exited)).Must().Throw<HeskNotBorrowedException>().Which.Message.Must().Contain("has exited");
   }

   [XF] public void a_program_that_is_on_no_hesk_throws_a_HeskNotBorrowedException()
   {
      using var thisProcess = Process.GetCurrentProcess();
      Invoking(() => IHesk.Open(thisProcess)).Must().Throw<HeskNotBorrowedException>();
   }
}
