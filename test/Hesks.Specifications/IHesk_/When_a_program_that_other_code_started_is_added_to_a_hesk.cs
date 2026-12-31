using System.Diagnostics;
using Compze.Must;
using Compze.xUnitBDD;
using Hesks.Specifications.TestProgram;

namespace Hesks.Specifications.IHesk_;

public class When_a_program_that_other_code_started_is_added_to_a_hesk : HeskSpecification
{
   readonly IHesk _hesk;
   readonly Process _program;

   public When_a_program_that_other_code_started_is_added_to_a_hesk()
   {
      _hesk = Borrow(ProgramLifetime.Independent);
      _program = EndWithSpecification(Process.Start(TestProgram(Commands.Sleep))!);
      _hesk.Add(_program);
   }

   [XF] public void ending_all_programs_ends_it()
   {
      _hesk.EndAllPrograms();
      _program.HasExited.Must().BeTrue();
   }

   [XF] public void the_hesk_stays_borrowed_until_it_ends()
   {
      _hesk.Dispose();
      GetHeskName(_program).Must().Be(_hesk.Name);
   }

   [XF] public void adding_one_that_has_ended_does_nothing()
   {
      using var ended = Process.Start(TestProgram(Commands.DescribeItself))!;
      ended.WaitForExit(Timeout).Must().BeTrue();
      _hesk.Add(ended);
   }
}
