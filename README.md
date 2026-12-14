# Animated Park Project

A small animated amusement park scene built with C#, .NET 8, OpenTK, and OpenGL 3.3. The application opens a resizable desktop window with a 2D park scene and an ImGui control panel.

## Features

- Day and night backgrounds, with clouds that move across the sky.
- An animated Ferris wheel, carousel, flag, and balloons.
- Festival lights and fireworks that are shown in night mode.
- Per-animation play/pause and speed controls, plus visibility switches.
- A global pause, animation reset, and reset-all option.
- A 4:3 scene viewport that preserves the scene proportions as the window is resized.

## Requirements

- .NET 8 SDK
- A graphics driver that supports OpenGL 3.3

## Build and run

Run these commands from the repository root:

```sh
dotnet restore GraphicsScene.csproj
dotnet run --project GraphicsScene.csproj
```

To build without launching the application:

```sh
dotnet build GraphicsScene.csproj
```

The project file copies the contents of `Shaders/` beside the built application. `Program.cs` creates a 1000 × 600 window; the park itself uses an 800 × 600 logical coordinate space.

## Controls

| Input | Action |
|---|---|
| `Space` | Pause or resume the Ferris wheel |
| `Up` / `+` | Increase Ferris wheel speed |
| `Down` / `-` | Decrease Ferris wheel speed |
| `R` | Reset animation state and animation speeds |
| `D` | Toggle day/night mode |
| `F1` | Hide or show the control panel |
| `Esc` | Close the application |

The control panel also provides play/pause switches and speed sliders for each animated element, visibility switches, a global pause, and reset buttons.

## Project layout

```text
Core/       Window lifecycle and OpenGL shader handling
Objects/    Park scene elements, shape geometry, and GPU meshes
Shaders/    OpenGL vertex and fragment shaders
UI/         ImGui controller and reusable control widgets
Docs/       Architecture and team setup notes
Program.cs  Application entry point and window configuration
```

Scene objects build their geometry as meshes and draw through the shared shader. `ParkWindow` owns scene setup, animation updates, draw order, and resource cleanup. The UI stores control state, which `ParkWindow` applies to the scene.

## Dependencies

- [OpenTK 4.8.2](https://www.nuget.org/packages/OpenTK/4.8.2) for the window and OpenGL bindings
- [ImGui.NET 1.91.6.1](https://www.nuget.org/packages/ImGui.NET/1.91.6.1) for the control panel

## Further documentation

- [Architecture notes](Docs/ARCHITECTURE.md)
- [Team setup guide](Docs/TEAM_SETUP.md)
- [License](LICENSE.txt)
