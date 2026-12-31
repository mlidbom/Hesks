# Hesks

**A hesk is a hidden desktop of Windows. Hesks lends your program one to start other programs on, so that their windows neither cover yours nor take the focus.**

That is for tests that start real programs with real windows, and for anything else that works with windows that nobody needs to see.

```csharp
using System.Diagnostics;
using Hesks;

using var hesk = IHesk.Borrow(ProgramLifetime.BoundToBorrower);

using var program = hesk.Start(new ProcessStartInfo("MyProgram.exe"));

hesk.Run(() =>
{
   // This runs on the hesk, where EnumWindows, FindWindow and PostMessage find the windows of MyProgram.
});

// Disposing the hesk ends MyProgram.
```

It isn't a virtual desktop: the user can't switch to it.

## What it does

- **Lends each borrower a hesk of its own.** If all are borrowed, it creates another one.
- **Releases a hesk automatically,** once its borrower is done with it and the programs on it have ended. That works also when the borrower crashes, or a program is left running.
- **Reuses hesks,** also in later runs of your program and in other programs. Each desktop that Windows creates slows down the screen a little until Windows' window manager restarts, even after the desktop is closed. So hesks stay open until the user signs out.

## What happens to the programs

You choose when you borrow the hesk what happens to the programs on it when you dispose the `IHesk`, or your process exits or crashes:

| `ProgramLifetime` | The programs | For |
|---|---|---|
| `BoundToBorrower` | End | A test |
| `Independent` | Continue. The hesk stays borrowed until they have ended | A program that somebody uses afterwards |

`IHesk.EndAllPrograms` ends them at any time.

**Start an independent program with `ProcessStartInfo.StartDetached`.** Otherwise, it inherits the standard output of your process, and a shell that reads that output waits until the program has ended too.

## Using a hesk from several processes

A process can open the hesk that a certain program is on, such as when an earlier command started the program:

```csharp
using var program = Process.GetProcessById(storedProcessId); // Check its StartTime too: Windows reuses process ids.
using var hesk = IHesk.Open(program);
hesk.EndAllPrograms();
```

It throws a `HeskNotBorrowedException` if the program has exited, or isn't on a hesk.

`IHesk.Name` is the name of the desktop in Windows, such as `Hesks.1`, by which other tools can find the desktop. Don't use it to recognize your hesk later: the next borrower gets the same desktop with the same name.

## Starting programs with your own code

`IHesk.Start` takes a `ProcessStartInfo` and returns a `Process`, as `Process.Start` does. If you start programs in some other way, start them on the desktop with the name `IHesk.Name`, and then call `IHesk.Add`. Otherwise, the hesk is released while they still run on it.

## Limits

- **Real mouse and keyboard input can't reach a hesk.** Windows gives it to the desktop that is shown. Post messages to the windows instead, or use UI Automation, from `IHesk.Run`.
- **A program that something else starts for your program isn't on the hesk,** such as one started by Windows' task scheduler, or by a program that is running already.
- **Programs on a hesk can't leave the job objects that they are in.** Windows refuses to start a process with `CREATE_BREAKAWAY_FROM_JOB` there.
- **Programs on different hesks can still share a process,** if they reuse one that is running. Programs with a WebView2 web view share a browser process when they have the same data folder, and that process is on the hesk of the program that started first. The web view of the other one can then fail, and ending all programs on the first hesk ends the browser process for both. Give each program a data folder of its own, such as with the environment variable `WEBVIEW2_USER_DATA_FOLDER`.
- **A build on a hesk can keep it borrowed.** With .NET's default settings, `dotnet build` leaves an MSBuild server running for later builds. `IHesk.EndAllPrograms` ends it, but another build may be using it by then. Set the environment variable `MSBUILDDISABLENODEREUSE` to `1` to have no such server.
- **Programs that run as administrator don't share hesks with those that don't.**

## How it works

A process without a window holds the hesks open: a command prompt, `cmd.exe`, that waits for input that never comes. The first program that borrows a hesk starts it. It takes about 10 MB.

It is started through Windows Management Instrumentation, because test runners often end all processes that they have started, also indirectly. If you end it, hesks that are borrowed can't be used to start more programs, and the next borrower starts a new one.

## Requirements

Windows and .NET 11.
