using System.Diagnostics;
using Compze;
using Compze.Threading;
using Compze.Threading.Interprocess.ResourceAccess;
using Hesks._private.Pool.State;
using Hesks._private.Windows.Desktops;
using Hesks._private.Windows.Jobs;

namespace Hesks._private.Pool;

///<summary>The hesks that the programs in this logon session share.</summary>
sealed class HeskPool
{
   const int StateFormatVersion = 1;
   const int MaxStateBytes = 256 * 1024;

   ///<summary>The pool of this process: programs that run as administrator have one of their own, because Windows doesn't let others use their processes and desktops.</summary>
   public static HeskPool Current => LazyCurrent.Value;

   static readonly LazyBX<HeskPool> LazyCurrent = new(() => new HeskPool(Environment.IsPrivilegedProcess ? "Hesks.Elevated" : "Hesks"));

   readonly string _name;
   readonly IInterprocessObject<HeskPoolState> _state;

   HeskPool(string name)
   {
      _name = name;
      _state = IInterprocessObject.NewGlobal(GetStateFile(name), IInterprocessObjectSerializer.Json<HeskPoolState>(), createDefault: () => new HeskPoolState(), MaxStateBytes);
   }

   public BorrowedHesk Borrow(ProgramLifetime programLifetime)
   {
      if(!Enum.IsDefined(programLifetime)) throw new ArgumentOutOfRangeException(nameof(programLifetime), programLifetime, message: null);
      return Update((it, obsoleteHandles) =>
      {
         var borrowing = it.Borrow(_name, programLifetime, obsoleteHandles);
         return new BorrowedHesk(this, Desktop.Open(borrowing.HeskName), borrowing, programLifetime);
      });
   }

   public OpenedHesk Open(Process program)
   {
      ArgumentNullException.ThrowIfNull(program);
      try
      {
         return _state.Read(it =>
         {
            var borrowing = it.GetBorrowing(program);
            return new OpenedHesk(this, Desktop.Open(borrowing.HeskName), borrowing);
         });
      }
      catch(InvalidOperationException) when(program.HasExited) // Process.SafeHandle throws it if the program exited before the handle was opened.
      {
         throw HeskNotBorrowedException.ForProgram(program);
      }
   }

   ///<summary>Adds the program that <paramref name="startInJobs"/> puts in the jobs that it is called with to the borrowing.</summary>
   public Process AddProgram(BorrowingReference borrowing, Func<IReadOnlyList<Job>, Process> startInJobs) =>
      Update((it, obsoleteHandles) => it.AddProgram(borrowing, obsoleteHandles, startInJobs));

   ///<summary>The jobs of all programs of the borrowing. None if the hesk has been borrowed again since, because it was released then.</summary>
   public IReadOnlyList<Job> GetTrackingJobs(BorrowingReference borrowing) => _state.Read(it => it.GetTrackingJobs(borrowing));

   public void Release(BorrowingReference borrowing) => Update((it, obsoleteHandles) => it.Release(borrowing, obsoleteHandles));

   void Update(Action<HeskPoolState, ObsoleteHandles> update) => Update(update.ToFunc());

   T Update<T>(Func<HeskPoolState, ObsoleteHandles, T> update)
   {
      var obsoleteHandles = new ObsoleteHandles();
      var result = _state.Update(it => update(it, obsoleteHandles));
      obsoleteHandles.CloseAll();
      return result;
   }

   static FileInfo GetStateFile(string poolName)
   {
      using var currentProcess = Process.GetCurrentProcess();
      var folder = Directory.CreateDirectory(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Hesks", $"session-{currentProcess.SessionId}"));
      return new FileInfo(Path.Combine(folder.FullName, $"{poolName}.v{StateFormatVersion}.f{IInterprocessObject.FileFormatVersion}.json"));
   }
}
