using Compze.Must;
using Compze.xUnitBDD;
using Hesks.Specifications.TestProgram;
using static Compze.Must.MustActions;

namespace Hesks.Specifications.IHesk_;

public class When_code_is_run_on_a_hesk : HeskSpecification
{
   readonly IHesk _hesk;

   public When_code_is_run_on_a_hesk() => _hesk = Borrow();

   [XF] public void it_runs_on_the_desktop_of_the_hesk() => _hesk.Run(() => WindowsDesktops.GetCurrentThreadsDesktopName()).Must().Be(_hesk.Name);
   [XF] public void it_runs_on_another_thread() => _hesk.Run(() => Environment.CurrentManagedThreadId).Must().NotBe(Environment.CurrentManagedThreadId);

   [XF] public void an_exception_that_it_throws_is_thrown_to_the_caller()
   {
      var exception = new InvalidOperationException("from the hesk");
      Invoking(() => _hesk.Run(() => throw exception)).Must().Throw<InvalidOperationException>().Which.Must().Be(exception);
   }

   [XF] public void code_without_a_result_has_run_when_the_call_returns()
   {
      var hasRun = false;
      _hesk.Run(() => { hasRun = true; });
      hasRun.Must().BeTrue();
   }
}
