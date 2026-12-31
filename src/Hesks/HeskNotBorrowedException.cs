namespace Hesks;

///<summary>Thrown when something requires a hesk to be borrowed, and it isn't, or no longer by the same borrower.</summary>
///<remarks>A borrower gets it only if the process that holds hesks open was ended, such as in the task manager. All borrowed hesks are lost then.</remarks>
public sealed class HeskNotBorrowedException : Exception
{
   HeskNotBorrowedException(string name, string message) : base(message) => Name = name;

   internal static HeskNotBorrowedException ForReleasedHesk(string name) =>
      new(name, $"The hesk {name} isn't borrowed, or no longer by the same borrower. A hesk is released once its borrower is done with it and the programs on it have ended.");

   internal static HeskNotBorrowedException ForLostHesk(string name) =>
      new(name, $"The hesk {name} is lost, because the process that held it open was ended: a cmd.exe whose command line mentions Hesks. Programs can still be running on the hesk, but nothing knows which.");

   ///<summary>The <see cref="IHesk.Name"/> of the hesk.</summary>
   public string Name { get; }
}
