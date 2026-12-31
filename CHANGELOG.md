# Changelog

## 0.2.0-alpha

**Breaking changes:**

- **`IHesk.Open` takes a program on the hesk, not the name of the hesk.** A stored name could lead to the hesk of a later borrower. Store the id and the start time of the program that you start on the hesk, and open the hesk by that process.
- **`HeskNotBorrowedException.Name` is removed.** The message names the hesk or the program, and says what has happened.

**Fixed:**

- `IHesk.EndAllPrograms` on an opened hesk returned without ending anything if the process that holds hesks open had been ended. It throws a `HeskNotBorrowedException` now, as it does for the borrower.

**Changed:**

- Stack traces name the source files by their place in the repository.
- The documentation says how to start a program that outlives its starter, and that a build can keep a hesk borrowed.

## 0.1.0-alpha

The first version.

- `IHesk.Borrow` lends your program a hidden desktop, and reuses one that is free.
- `IHesk.Start` starts programs on it, `IHesk.Add` adds those that other code has started, and `IHesk.EndAllPrograms` ends them.
- `IHesk.Run` runs code on it.
- `IHesk.Open` opens one that is borrowed already, by its name.
