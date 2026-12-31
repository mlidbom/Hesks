using System.ComponentModel;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;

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

   ///<summary>The name to start a process on it by.</summary>
   public string StartupName => $@"{WindowStation.CurrentName}\{Name}";

   public static Desktop Create(string name)
   {
      var handle = CreateDesktop(name, device: 0, deviceMode: 0, flags: 0, AllAccess, attributes: 0);
      return handle.IsInvalid ? throw new Win32Exception(Marshal.GetLastPInvokeError(), $"Could not create the desktop {name}.") : new Desktop(name, handle);
   }

   public static Desktop Open(string name)
   {
      var handle = OpenDesktop(name, flags: 0, inheritHandle: false, AllAccess);
      return handle.IsInvalid ? throw new Win32Exception(Marshal.GetLastPInvokeError(), $"Could not open the desktop {name}.") : new Desktop(name, handle);
   }

   public static bool Exists(string name)
   {
      using var handle = OpenDesktop(name, flags: 0, inheritHandle: false, AllAccess);
      return !handle.IsInvalid || Marshal.GetLastPInvokeError() != FileNotFound;
   }

   ///<summary>Runs <paramref name="work"/> on a new thread, because Windows doesn't move a thread that has a window to another desktop.</summary>
   public T Run<T>(Func<T> work)
   {
      var result = default(T);
      ExceptionDispatchInfo? failure = null;
      var thread = new Thread(() =>
      {
         try
         {
            AttachCurrentThread();
            result = work();
         }
#pragma warning disable CA1031 // The calling thread throws it.
         catch(Exception exception)
#pragma warning restore CA1031
         {
            failure = ExceptionDispatchInfo.Capture(exception);
         }
      }) { Name = $"On the desktop {Name}", IsBackground = true };
      thread.Start();
      thread.Join();
      failure?.Throw();
      return result!;
   }

   void AttachCurrentThread()
   {
      if(!SetThreadDesktop(Handle)) throw new Win32Exception(Marshal.GetLastPInvokeError(), $"Could not put a thread on the desktop {Name}.");
   }

   public void Dispose() => Handle.Dispose();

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
