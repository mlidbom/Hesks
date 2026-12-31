using System.Diagnostics;
using System.Text.Json;
using Hesks;
using Hesks.Specifications.TestProgram;

switch(args)
{
   case [Commands.DescribeItself, ..]:
      Console.WriteLine(JsonSerializer.Serialize(ProgramDescription.OfThisProgram()));
      return 0;

   case [Commands.Echo]:
      Console.WriteLine($"output: {Console.In.ReadToEnd()}");
      Console.Error.WriteLine("error");
      return 42;

   case [Commands.Sleep]:
      Thread.Sleep(Timeout.Infinite);
      return 0;

   case [Commands.ShowWindow, var title]:
      WindowsDesktops.ShowMessageBox(title);
      return 0;

   case [Commands.StartSleepingChildAndExit]:
      using(var child = Process.Start(new ProcessStartInfo(Environment.ProcessPath!, [Commands.Sleep]) { InheritedHandles = [], StartDetached = true })!) Console.WriteLine(child.Id);
      return 0;

   case [Commands.BorrowHeskAndStartSleepingProgram, var programLifetime]:
      // Not disposed: the specifications end this process while the hesk is borrowed.
      var hesk = IHesk.Borrow(Enum.Parse<ProgramLifetime>(programLifetime));
      using(var program = hesk.Start(new ProcessStartInfo(Environment.ProcessPath!, [Commands.Sleep]) { StartDetached = true })) Console.WriteLine(JsonSerializer.Serialize(new BorrowedHesk(hesk.Name, program.Id)));
      Console.In.ReadToEnd();
      return 0;

   default: throw new ArgumentException($"Unknown command: {string.Join(' ', args)}");
}
