# Run on the .NET Framework that comes with Windows

The app targets .NET Framework 4.8 instead of .NET 9. Windows 11, and Windows 10 since version 1903, include it, so the `.exe` is 1.1 MB and nothing has to be installed. On .NET 9 the `.exe` carried its own .NET and WPF: 172 MB, or 46 MB after removing unused parts and compressing. The 1.5 MB .NET 9 build needs the Desktop Runtime installed. .NET Framework 4.8 also started faster (0.13 s against 0.4 s) and opened the Wheel as fast.

The cost is that .NET Framework gets no new features. Newer C# works through PolySharp, and functions it lacks are in `Compat`. `LibraryImport` and Vortice 3 are unavailable, so the app uses `DllImport` and Vortice 2.4.2.
