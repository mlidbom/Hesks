using System.Diagnostics;
using Compze.Must;
using Compze.xUnitBDD;
using Hesks.Specifications.TestProgram;
using static Compze.Must.MustActions;

namespace Hesks.Specifications.IHesk_;

public class When_a_borrowed_hesk_is_opened_by_its_name : HeskSpecification
{
   readonly Process _borrower, _programOfTheBorrower;
   readonly IHesk _opened;

   public When_a_borrowed_hesk_is_opened_by_its_name()
   {
      (_borrower, var hesk, _programOfTheBorrower) = StartOtherBorrower(ProgramLifetime.BoundToBorrower);
      _opened = DisposeWithSpecification(IHesk.Open(hesk.Name));
   }

   [XF] public void code_runs_on_the_same_desktop() => _opened.Run(WindowsDesktops.GetCurrentThreadDesktopName).Must().Be(_opened.Name);
   [XF] public void programs_start_on_the_same_desktop() => RunOn<ProgramDescription>(_opened, TestProgramWithOutput(Commands.DescribeItself)).Desktop.Must().Be(_opened.Name);

   [XF] public void ending_all_programs_ends_those_of_the_borrower()
   {
      _opened.EndAllPrograms();
      _programOfTheBorrower.HasExited.Must().BeTrue();
   }

   public class and_disposed : When_a_borrowed_hesk_is_opened_by_its_name
   {
      public and_disposed() => _opened.Dispose();

      [XF] public void the_programs_of_the_borrower_still_run() => _programOfTheBorrower.HasExited.Must().BeFalse();
      [XF] public void the_hesk_is_still_borrowed() => IsBorrowed(_opened.Name).Must().BeTrue();
   }

   public class and_the_borrower_crashes : When_a_borrowed_hesk_is_opened_by_its_name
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
         Invoking(() => _opened.Start(TestProgram(Commands.Sleep))).Must().Throw<HeskNotBorrowedException>().Which.Name.Must().Be(_opened.Name);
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

   [XF] public void with_a_name_that_no_hesk_has_it_throws_a_HeskNotBorrowedException() => Invoking(() => IHesk.Open("no such hesk")).Must().Throw<HeskNotBorrowedException>();
}
