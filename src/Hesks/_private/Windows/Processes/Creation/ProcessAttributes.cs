using System.ComponentModel;
using System.Runtime.InteropServices;
using Hesks._private.Windows.Jobs;

namespace Hesks._private.Windows.Processes.Creation;

///<summary>The attributes that a process is created with: the only handles that it inherits, and the jobs that it is in.</summary>
sealed unsafe partial class ProcessAttributes : IDisposable
{
   const nuint HandleListAttribute = 0x00020002, JobListAttribute = 0x0002000D;
   const int MaxAttributes = 2;
   const nint InvalidHandle = -1;

   // Windows reads the values only when it creates the process, so they must stay where they are until then.
   readonly nint* _values;

   ///<param name="standardHandles">Each is inheritable, or 0 or -1 if there is none.</param>
   ///<param name="jobs">Must stay open until the process is created.</param>
   public ProcessAttributes(IReadOnlyList<nint> standardHandles, IReadOnlyList<Job> jobs)
   {
      nint[] inheritedHandles = [.. standardHandles.Where(it => it is not 0 and not InvalidHandle).Distinct()];
      nint[] jobHandles = [.. jobs.Select(it => it.Handle.DangerousGetHandle())];
      HasInheritedHandles = inheritedHandles.Length > 0;

      nuint size = 0;
      InitializeProcThreadAttributeList(null, MaxAttributes, flags: 0, ref size);
      List = NativeMemory.Alloc(size);
      _values = (nint*)NativeMemory.Alloc((nuint)(inheritedHandles.Length + jobHandles.Length), (nuint)sizeof(nint));
      if(!InitializeProcThreadAttributeList(List, MaxAttributes, flags: 0, ref size)) throw new Win32Exception(Marshal.GetLastPInvokeError(), "Could not initialize the attributes of a process.");
      if(HasInheritedHandles) Add(HandleListAttribute, inheritedHandles, _values);
      Add(JobListAttribute, jobHandles, _values + inheritedHandles.Length);
   }

   public void* List { get; }

   public bool HasInheritedHandles { get; }

   void Add(nuint attribute, nint[] handles, nint* values)
   {
      handles.CopyTo(new Span<nint>(values, handles.Length));
      if(!UpdateProcThreadAttribute(List, flags: 0, attribute, values, (nuint)(handles.Length * sizeof(nint)), previousValue: null, returnSize: null))
         throw new Win32Exception(Marshal.GetLastPInvokeError(), "Could not set an attribute of a process.");
   }

   public void Dispose()
   {
      DeleteProcThreadAttributeList(List);
      NativeMemory.Free(List);
      NativeMemory.Free(_values);
   }

   [LibraryImport("kernel32.dll", SetLastError = true)]
   [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
   [return: MarshalAs(UnmanagedType.Bool)]
   private static partial bool InitializeProcThreadAttributeList(void* list, int attributeCount, uint flags, ref nuint size);

   [LibraryImport("kernel32.dll", SetLastError = true)]
   [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
   [return: MarshalAs(UnmanagedType.Bool)]
   private static partial bool UpdateProcThreadAttribute(void* list, uint flags, nuint attribute, void* value, nuint size, void* previousValue, nuint* returnSize);

   [LibraryImport("kernel32.dll")]
   [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
   private static partial void DeleteProcThreadAttributeList(void* list);
}
