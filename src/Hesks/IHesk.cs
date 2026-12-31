using System.ComponentModel;
using System.Diagnostics;
using Hesks._private.Pool;

namespace Hesks;

///<summary>A hesk: a hidden desktop of Windows, borrowed to start programs on.<br/>
/// It is never shown, so the windows of those programs neither cover the user's nor take the focus.</summary>
///<remarks>
///<para>Not a virtual desktop, which the user can switch to.</para>
///<para>Hesks are reused. Each desktop that Windows creates slows the user's screen a little until Windows' window manager restarts,<br/>
/// also after the desktop is closed. So a hesk that is released stays open for the next borrower, until the user signs out.</para>
///<para>A hesk is released once both of these are true:<br/>
/// - Its borrower has disposed the <see cref="IHesk"/>, or has exited or crashed.<br/>
/// - The programs on it have ended: those started with <see cref="Start"/> or added with <see cref="Add"/>, and all that they started.</para>
///<para>Disposing a hesk that was borrowed with <see cref="ProgramLifetime.BoundToBorrower"/> does as <see cref="EndAllPrograms"/> does, and throws the same exceptions.</para>
///</remarks>
public interface IHesk : IDisposable
{
   ///<summary>Borrows a hesk that nobody else has borrowed, or creates one if there is none.</summary>
   ///<param name="programLifetime">What happens to the programs on it when this process is done with it.</param>
   public static IHesk Borrow(ProgramLifetime programLifetime) => HeskPool.Current.Borrow(programLifetime);

   ///<summary>Opens the borrowed hesk that <paramref name="program"/> is on, such as when an earlier command borrowed the hesk and started the program.</summary>
   ///<remarks>
   ///<para>Disposing the <see cref="IHesk"/> that this returns neither ends programs nor releases the hesk.</para>
   ///<para>The program can exit at any time, also during this call. When the call throws, <see cref="Process.HasExited"/> tells whether it has.</para>
   ///</remarks>
   ///<param name="program">A program that was started with <see cref="Start"/> or added with <see cref="Add"/>, or one that such a program has started.</param>
   ///<exception cref="HeskNotBorrowedException">The program has exited, or it isn't on a borrowed hesk, or the process that holds hesks open was ended.</exception>
   public static IHesk Open(Process program) => HeskPool.Current.Open(program);

   ///<summary>The name of the desktop in Windows, such as <c>Hesks.1</c>. Other tools can find the desktop by it.</summary>
   ///<remarks>The next borrower gets the same desktop, with the same name.</remarks>
   string Name { get; }

   ///<summary>Starts a program on the hesk, as <see cref="Process.Start(ProcessStartInfo)"/> starts one on the desktop of this process.</summary>
   ///<remarks>
   ///<para>What the program itself starts is on the hesk too, unless something else starts it for the program, such as Windows' task scheduler.</para>
   ///<para>The program inherits no handles but its standard input, output and error.</para>
   ///</remarks>
   ///<exception cref="HeskNotBorrowedException">The hesk is no longer borrowed, such as because its borrower has released it since it was opened with <see cref="Open"/>.</exception>
   ///<exception cref="Win32Exception">Windows could not start the program.</exception>
   ///<exception cref="NotSupportedException"><paramref name="startInfo"/> uses <see cref="ProcessStartInfo.UserName"/>, <see cref="ProcessStartInfo.StartSuspended"/>,<br/>
   /// <see cref="ProcessStartInfo.InheritedHandles"/> or <see cref="ProcessStartInfo.KillOnParentExit"/>. The <see cref="ProgramLifetime"/> replaces the last.</exception>
   ///<exception cref="InvalidOperationException"><paramref name="startInfo"/> uses <see cref="ProcessStartInfo.UseShellExecute"/>.</exception>
   Process Start(ProcessStartInfo startInfo);

   ///<summary>Makes a program that other code has started one of the programs on this hesk, so that it is ended with them, and the hesk isn't released before it has ended.</summary>
   ///<remarks>
   ///<para>It doesn't move the program: the other code must start it on the desktop with the <see cref="Name"/> of this hesk.</para>
   ///<para>What the program started before it was added isn't included. What it starts afterwards is.</para>
   ///<para>Does nothing if the program has ended already.</para>
   ///</remarks>
   ///<exception cref="HeskNotBorrowedException">The hesk is no longer borrowed, such as because its borrower has released it since it was opened with <see cref="Open"/>.</exception>
   void Add(Process process);

   ///<summary>Ends the programs on the hesk, and returns once they have ended.</summary>
   ///<exception cref="TimeoutException">A program has not ended within 30 seconds.</exception>
   ///<exception cref="HeskNotBorrowedException">The process that holds hesks open was ended, so nothing knows which programs are on the hesk.</exception>
   void EndAllPrograms();

   ///<summary>Runs <paramref name="work"/> on a new thread on the hesk, and returns what it returns, or throws what it throws.</summary>
   ///<remarks>Windows lets only a thread that is on the same desktop as a window send messages to it, or find it with <c>EnumWindows</c>.</remarks>
   T Run<T>(Func<T> work);

   ///<inheritdoc cref="Run{T}"/>
   void Run(Action work);
}
