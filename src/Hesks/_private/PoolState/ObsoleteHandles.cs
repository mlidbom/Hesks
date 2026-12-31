using Hesks._private.Windows;

namespace Hesks._private.PoolState;

///<summary>Handles in other processes that a change of the <see cref="HeskPoolState"/> leaves unused.</summary>
///<remarks>They are closed only once the change is stored. If this process ended between the two in the opposite order, the stored state would contain handles that no longer exist.</remarks>
sealed class ObsoleteHandles
{
   readonly List<(ProcessHandles Owner, long Handle)> _handles = [];

   public void Add(ProcessHandles owner, long handle) => _handles.Add((owner, handle));

   public void CloseAll()
   {
      foreach(var (owner, handle) in _handles) owner.Close(handle);
   }
}
