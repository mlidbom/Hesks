using Compze.Must;
using Compze.xUnitBDD;
using Hesks.Specifications.TestProgram;
using static Compze.Must.MustActions;

namespace Hesks.Specifications.IHesk_;

public class When_a_hesk_is_borrowed : HeskSpecification
{
   readonly IHesk _hesk;

   public When_a_hesk_is_borrowed() => _hesk = Borrow();

   [XF] public void its_name_is_that_of_a_desktop_other_than_the_one_of_the_borrower() => _hesk.Name.Must().NotBe(WindowsDesktops.GetCurrentThreadsDesktopName());
   [XF] public void a_desktop_with_its_name_exists() => WindowsDesktops.Exists(_hesk.Name).Must().BeTrue();
   [XF] public void another_that_is_borrowed_meanwhile_is_another_desktop() => Borrow().Name.Must().NotBe(_hesk.Name);
   [XF] public void another_process_borrows_another_one() => StartOtherBorrower(ProgramLifetime.BoundToBorrower).Hesk.Name.Must().NotBe(_hesk.Name);

   public class and_disposed : When_a_hesk_is_borrowed
   {
      public and_disposed() => _hesk.Dispose();

      [XF] public void its_desktop_still_exists() => WindowsDesktops.Exists(_hesk.Name).Must().BeTrue();
      [XF] public void it_can_be_disposed_again() => _hesk.Dispose();
      [XF] public void starting_a_program_on_it_throws_an_ObjectDisposedException() => Invoking(() => _hesk.Start(TestProgram(Commands.Sleep))).Must().Throw<ObjectDisposedException>();
      [XF] public void running_code_on_it_throws_an_ObjectDisposedException() => Invoking(() => _hesk.Run(() => {})).Must().Throw<ObjectDisposedException>();
      [XF] public void ending_its_programs_throws_an_ObjectDisposedException() => Invoking(_hesk.EndAllPrograms).Must().Throw<ObjectDisposedException>();
   }

   ///<summary>Other programs on the computer borrow hesks too, so it isn't always the same one.</summary>
   [XF] public void borrowing_and_disposing_many_after_each_other_creates_few_desktops()
   {
      const int borrowings = 20;
      var names = new HashSet<string>();
      for(var borrowing = 0; borrowing < borrowings; borrowing++)
      {
         using var hesk = IHesk.Borrow(ProgramLifetime.BoundToBorrower);
         names.Add(hesk.Name);
      }
      names.Count.Must().BeLessThan(borrowings / 2);
   }

   [XF] public void an_undefined_lifetime_is_refused() => Invoking(() => IHesk.Borrow(0)).Must().Throw<ArgumentOutOfRangeException>();
}
