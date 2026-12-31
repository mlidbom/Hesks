using System.ComponentModel;
using System.Runtime.InteropServices;
using Compze.Threading.Tasks;

namespace Hesks._private.Windows.Desktops;

///<summary>A desktop of the window station that this process runs in.</summary>
sealed partial class Desktop : IDisposable
{
   const uint AllAccess = 0x10000000;
   const int FileNotFound = 2;

   Desktop(string name, SafeDesktopHandle handle)
   {
      Name = name;
      Handle = handle;
   }

   public string Name { get; }

   public SafeDesktopHandle Handle { get; }

   ///<summary>The name with that of the window station, such as <c>WinSta0\Hesks.1</c>. Windows needs it to start a process on the desktop.</summary>
   public string QualifiedName => $@"{WindowStation.CurrentName}\{Name}";

   public static Desktop Create(string name)
   {
      var handle = CreateDesktop(name, device: 0, deviceMode: 0, flags: 0, AllAccess, attributes: 0);
      return handle.IsInvalid ? throw new Win32Exception($"Could not create the desktop {name}.") : new Desktop(name, handle);
   }

   public static Desktop Open(string name)
   {
      var handle = OpenHandle(name);
      return handle.IsInvalid ? throw new Win32Exception($"Could not open the desktop {name}.") : new Desktop(name, handle);
   }

   public static bool Exists(string name)
   {
      using var handle = OpenHandle(name);
      return !handle.IsInvalid || Marshal.GetLastPInvokeError() != FileNotFound;
   }

   ///<summary>Runs <paramref name="work"/> on a thread of its own, because Windows doesn't move a thread that has a window to another desktop.</summary>
   public T Run<T>(Func<T> work)
   {
      var running = Task.RunOnDedicatedThreadAsync(() =>
      {
         AttachCurrentThread();
         return work();
      });
#pragma warning disable VSTHRD002 // Synchronous by design: the caller waits for the work, which never runs on the caller's thread.
      return running.GetAwaiter().GetResult();
#pragma warning restore VSTHRD002
   }

   public void Dispose() => Handle.Dispose();

   static SafeDesktopHandle OpenHandle(string name) => OpenDesktop(name, flags: 0, inheritHandle: false, AllAccess);

   void AttachCurrentThread()
   {
      if(!SetThreadDesktop(Handle)) throw new Win32Exception($"Could not put a thread on the desktop {Name}.");
   }

   [LibraryImport("user32.dll", EntryPoint = "CreateDesktopW", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
   [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
   private static partial SafeDesktopHandle CreateDesktop(string name, nint device, nint deviceMode, uint flags, uint access, nint attributes);

   [LibraryImport("user32.dll", EntryPoint = "OpenDesktopW", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
   [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
   private static partial SafeDesktopHandle OpenDesktop(string name, uint flags, [MarshalAs(UnmanagedType.Bool)] bool inheritHandle, uint access);

   [LibraryImport("user32.dll", SetLastError = true)]
   [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
   [return: MarshalAs(UnmanagedType.Bool)]
   private static partial bool SetThreadDesktop(SafeDesktopHandle desktop);
}
