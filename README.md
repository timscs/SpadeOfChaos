# Spades of Chaos for Windows

See [CHANGELOG.md](CHANGELOG.md) for Windows v8 changes and shortcuts.

Native Godot 4.4.1 .NET and C# port of Hearts Quartet web v2.1.
Open Quartet/project.godot in the .NET edition with .NET 8 SDK installed.
Build the solution before running. Install matching .NET export templates
and use Windows Desktop (x86_64). Create the sibling win folder first
or select an output folder in the export dialog.

- Hearts.cs holds the rules, CPU decisions, capture piles and scoring.
- Main.cs runs the menu, game phases, drawing, portraits and audio.
- Menu() is the entry point for adding a new game.
- Run dotnet run --project Tests to simulate 4,000 rounds.
- The Windows build uses local settings, a new menu and exit flow,
  four animated portraits with short text reactions, and visible captures.
  No in-game New Game button is present.
Lounge and Shuffle are original mono 22050 Hz signed 16-bit PCM resources embedded in Quartet.dll. Run music.py with Python and NumPy from the source root to regenerate them.
