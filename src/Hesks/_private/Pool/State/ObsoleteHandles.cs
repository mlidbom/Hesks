using Hesks._private.Windows.Processes;

namespace Hesks._private.Pool.State;

///<summary>Handles in other processes that a change of the <see cref="HeskPoolState"/> leaves unused.</summary>
///<remarks>They are closed only once the change is stored. If this process ended between the two in the opposite order, the stored state would contain handles that no longer exist.</remarks>
sealed class ObsoleteHandles
{
   readonly List<(ProcessHandleTable Owner, long Handle)> _handles = [];

   public void Add(ProcessHandleTable owner, long handle) => _handles.Add((owner, handle));

   public void CloseAll()
   {
      foreach(var (owner, handle) in _handles) owner.Close(handle);
   }
}
