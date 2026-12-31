using System.Diagnostics;
using System.Globalization;

namespace Hesks;

///<summary>Thrown when something requires a hesk to be borrowed, and it isn't, or no longer by the same borrower.</summary>
///<remarks>A borrower gets it only if the process that holds hesks open was ended, such as in the task manager. All borrowed hesks are lost then.</remarks>
public sealed class HeskNotBorrowedException : Exception
{
   const string LostHeskExplanation = "the process that held it open was ended: a cmd.exe whose command line mentions Hesks";

   HeskNotBorrowedException(string message) : base(message) {}

   internal static HeskNotBorrowedException ForReleasedHesk(string name) =>
      new($"The hesk {name} is no longer borrowed by the same borrower. A hesk is released once its borrower is done with it and the programs on it have ended.");

   internal static HeskNotBorrowedException ForLostHesk(string name) =>
      new($"The hesk {name} is lost, because {LostHeskExplanation}. Programs can still be running on the hesk, but nothing knows which.");

   internal static HeskNotBorrowedException ForProgram(Process program) =>
      new(string.Create(CultureInfo.InvariantCulture, $"The program with the process id {program.Id} isn't on a borrowed hesk, because ")
        + (program.HasExited ? "it has exited." : $"it was neither started on one nor added to one, or its hesk is lost, because {LostHeskExplanation}."));
}
