namespace Hesks;

///<summary>What happens to the programs on a hesk when its borrower disposes the <see cref="IHesk"/>, exits or crashes.</summary>
public enum ProgramLifetime
{
   ///<summary>They end. For a test, whose programs nobody needs afterwards.</summary>
   BoundToBorrower = 1,

   ///<summary>They continue, and the hesk stays borrowed until they have ended. For a program that somebody uses after the borrower is done.</summary>
   Independent = 2
}
