using System.Diagnostics;
using Compze.Must;
using Compze.xUnitBDD;
using Hesks.Specifications.TestProgram;

namespace Hesks.Specifications.IHesk_;

public class When_the_borrower_is_done_with_a_hesk : HeskSpecification
{
   public class because_it_disposed_it : When_the_borrower_is_done_with_a_hesk
   {
      public class whose_programs_are_bound_to_the_borrower : because_it_disposed_it
      {
         readonly IHesk _hesk;
         readonly Process _program;

         public whose_programs_are_bound_to_the_borrower()
         {
            _hesk = Borrow(ProgramLifetime.BoundToBorrower);
            _program = DisposeWithSpecification(_hesk.Start(TestProgram(Commands.Sleep)));
            _hesk.Dispose();
         }

         [XF] public void they_have_ended() => _program.HasExited.Must().BeTrue();
      }

      public class whose_programs_are_independent : because_it_disposed_it
      {
         readonly IHesk _hesk;
         readonly Process _program;

         public whose_programs_are_independent()
         {
            _hesk = Borrow(ProgramLifetime.Independent);
            _program = EndWithSpecification(_hesk.Start(TestProgram(Commands.Sleep)));
            _hesk.Dispose();
         }

         [XF] public void they_still_run() => _program.HasExited.Must().BeFalse();
         [XF] public void it_stays_borrowed() => IsBorrowed(_hesk.Name).Must().BeTrue();
         [XF] public void the_next_borrower_gets_another_one() => Borrow().Name.Must().NotBe(_hesk.Name);
      }
   }

   public class because_it_crashed : When_the_borrower_is_done_with_a_hesk
   {
      public class whose_programs_are_bound_to_the_borrower : because_it_crashed
      {
         readonly Process _program;

         public whose_programs_are_bound_to_the_borrower()
         {
            (var borrower, _, _program) = StartOtherBorrower(ProgramLifetime.BoundToBorrower);
            borrower.Kill();
         }

         [XF] public void they_end() => _program.WaitForExit(Timeout).Must().BeTrue();
      }

      public class whose_programs_are_independent : because_it_crashed
      {
         readonly BorrowedHesk _hesk;
         readonly Process _program;

         public whose_programs_are_independent()
         {
            (var borrower, _hesk, _program) = StartOtherBorrower(ProgramLifetime.Independent);
            borrower.Kill();
            borrower.WaitForExit(Timeout).Must().BeTrue();
         }

         [XF] public void they_still_run() => _program.HasExited.Must().BeFalse();
         [XF] public void it_stays_borrowed() => IsBorrowed(_hesk.Name).Must().BeTrue();
         [XF] public void its_desktop_still_exists_once_they_have_ended()
         {
            _program.Kill();
            _program.WaitForExit(Timeout).Must().BeTrue();
            WindowsDesktops.Exists(_hesk.Name).Must().BeTrue();
         }
      }
   }
}
