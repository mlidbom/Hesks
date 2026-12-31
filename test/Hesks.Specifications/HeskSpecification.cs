using System.Diagnostics;
using System.Text.Json;
using Hesks.Specifications.TestProgram;

namespace Hesks.Specifications;

///<summary>Starts the test program, and ends what a specification leaves running.</summary>
public abstract class HeskSpecification : IDisposable
{
   protected static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

   static readonly string TestProgramPath = Path.Combine(AppContext.BaseDirectory, "Hesks.Specifications.TestProgram.exe");

   readonly Stack<IDisposable> _disposables = [];
   readonly List<Process> _processes = [];

   protected T DisposeWithSpecification<T>(T disposable) where T : IDisposable
   {
      _disposables.Push(disposable);
      return disposable;
   }

   protected IHesk Borrow(ProgramLifetime programLifetime = ProgramLifetime.BoundToBorrower) => DisposeWithSpecification(IHesk.Borrow(programLifetime));

   protected static ProcessStartInfo TestProgram(params string[] arguments) => new(TestProgramPath, arguments) { CreateNoWindow = true };

   protected static ProcessStartInfo TestProgramWithOutput(params string[] arguments) => new(TestProgramPath, arguments) { CreateNoWindow = true, RedirectStandardOutput = true };

   protected Process EndWithSpecification(Process process)
   {
      _processes.Add(process);
      return process;
   }

   protected Process FindProcess(int id) => EndWithSpecification(Process.GetProcessById(id));

   ///<summary>Runs the test program on the hesk until it exits, and reads what it writes as JSON.</summary>
   protected T RunOn<T>(IHesk hesk, ProcessStartInfo startInfo)
   {
      using var process = hesk.Start(startInfo);
      return JsonSerializer.Deserialize<T>(process.StandardOutput.ReadToEnd())!;
   }

   ///<summary>Another process that has borrowed a hesk and started a program on it.</summary>
   protected (Process Borrower, BorrowedHesk Hesk, Process Program) StartOtherBorrower(ProgramLifetime programLifetime)
   {
      var startInfo = TestProgramWithOutput(Commands.BorrowHeskAndStartSleepingProgram, programLifetime.ToString());
      startInfo.RedirectStandardInput = true;
      var borrower = EndWithSpecification(Process.Start(startInfo)!);
      var hesk = JsonSerializer.Deserialize<BorrowedHesk>(borrower.StandardOutput.ReadLine()!)!;
      return (borrower, hesk, FindProcess(hesk.ProgramId));
   }

   protected static bool IsBorrowed(string heskName)
   {
      try
      {
         IHesk.Open(heskName).Dispose();
         return true;
      }
      catch(HeskNotBorrowedException)
      {
         return false;
      }
   }

   protected static bool BecomesTrue(Func<bool> condition) => SpinWait.SpinUntil(condition, Timeout);

   public void Dispose()
   {
      foreach(var process in _processes)
         using(process)
            process.Kill();
      while(_disposables.TryPop(out var disposable)) disposable.Dispose();
      GC.SuppressFinalize(this);
   }
}
