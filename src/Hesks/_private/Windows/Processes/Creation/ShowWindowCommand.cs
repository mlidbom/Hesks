namespace Hesks._private.Windows.Processes.Creation;

///<summary>How Windows shows the first window of a process.</summary>
enum ShowWindowCommand : ushort
{
   Hide = 0,
   ShowNormal = 1,
   ShowMinimized = 2,
   ShowMaximized = 3
}
