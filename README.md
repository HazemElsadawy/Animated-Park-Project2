
<div align="center">
 
<!-- Place the showcase banner at: ./assets/readme-banner.png -->
<img src="./assets/readme-banner.png" alt="Animated Park Project — C# • .NET 8 • OpenTK • OpenGL 3.3 • ImGui" width="100%" />
 
<br />
 
# 🎡 Animated Park Project
 
**A small animated amusement park scene built with C#, .NET 8, OpenTK, and OpenGL 3.3.**
The application opens a resizable desktop window with a 2D park scene and an ImGui control panel.
 
<br />
 
![C#](https://img.shields.io/badge/C%23-512BD4?style=for-the-badge&logo=csharp&logoColor=white)
![.NET 8](https://img.shields.io/badge/.NET-8.0-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)
![OpenTK](https://img.shields.io/badge/OpenTK-4.8.2-00C2FF?style=for-the-badge)
![OpenGL](https://img.shields.io/badge/OpenGL-3.3-5586A4?style=for-the-badge&logo=opengl&logoColor=white)
![ImGui](https://img.shields.io/badge/ImGui.NET-1.91.6.1-F7B500?style=for-the-badge)
 
[Features](#-features) · [Requirements](#-requirements) · [Build & Run](#-build-and-run) · [Controls](#-controls) · [Layout](#-project-layout) · [Dependencies](#-dependencies) · [Docs](#-further-documentation) · [Team](#-project-team)
 
</div>
 
---
 
## 📸 Overview
 
> The park lives in an **800 × 600 logical coordinate space**, rendered inside a **1000 × 600** window created by `Program.cs`. The scene keeps a **4:3 viewport** no matter how the window is resized.
 
---
 
## ✨ Features
 
| | Feature |
|---|---|
| 🌗 | Day and night backgrounds, with clouds that move across the sky. |
| 🎡 | An animated Ferris wheel, carousel, flag, and balloons. |
| 🎆 | Festival lights and fireworks that are shown in night mode. |
| 🎛️ | Per-animation play/pause and speed controls, plus visibility switches. |
| ⏯️ | A global pause, animation reset, and reset-all option. |
| 🖼️ | A 4:3 scene viewport that preserves the scene proportions as the window is resized. |
 
---
 
## 📋 Requirements
 
- **.NET 8 SDK**
- A graphics driver that supports **OpenGL 3.3**
 
---
 
## 🚀 Build and run
 
Run these commands from the repository root:
 
```sh
dotnet restore GraphicsScene.csproj
dotnet run --project GraphicsScene.csproj
```
 
To build without launching the application:
 
```sh
dotnet build GraphicsScene.csproj
```
 
> [!NOTE]
> The project file copies the contents of `Shaders/` beside the built application. `Program.cs` creates a 1000 × 600 window; the park itself uses an 800 × 600 logical coordinate space.
 
---
 
## 🎮 Controls
 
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
 
---
 
## 🗂️ Project layout
 
```text
Core/       Window lifecycle and OpenGL shader handling
Objects/    Park scene elements, shape geometry, and GPU meshes
Shaders/    OpenGL vertex and fragment shaders
UI/         ImGui controller and reusable control widgets
Docs/       Architecture and team setup notes
Program.cs  Application entry point and window configuration
```
 
Scene objects build their geometry as meshes and draw through the shared shader. `ParkWindow` owns scene setup, animation updates, draw order, and resource cleanup. The UI stores control state, which `ParkWindow` applies to the scene.
 
<details>
<summary><b>How the pieces fit together</b></summary>
 
<br />
 
```text
UI (ImGui controls)  ──►  control state  ──►  ParkWindow  ──►  Scene objects
                                                  │                  │
                                                  │                  └─► build meshes ─► shared shader ─► draw
                                                  └─► setup · animation updates · draw order · cleanup
```
 
</details>
 
---
 
## 📦 Dependencies
 
- [OpenTK 4.8.2](https://www.nuget.org/packages/OpenTK/4.8.2) for the window and OpenGL bindings
- [ImGui.NET 1.91.6.1](https://www.nuget.org/packages/ImGui.NET/1.91.6.1) for the control panel
 
---
 
## 📚 Further documentation
 
- [Architecture notes](Docs/ARCHITECTURE.md)
- [Team setup guide](Docs/TEAM_SETUP.md)
- [License](LICENSE.txt)
 
---
 
## 👥 Project Team
 
<div align="center">
 
<table>
  <tr>
    <td align="center" colspan="5">
      <b>👑 Hazem Mohamed</b><br />
      <sub><b>Team Leader</b></sub>
    </td>
  </tr>
  <tr>
    <td align="center"><b>Rania Salah</b><br /><sub>Team Member</sub></td>
    <td align="center"><b>Mohamed Hany</b><br /><sub>Team Member</sub></td>
    <td align="center"><b>Abdel Rahman Shafey</b><br /><sub>Team Member</sub></td>
    <td align="center"><b>Othman Mohamed</b><br /><sub>Team Member</sub></td>
    <td align="center"><b>Ziad Assem</b><br /><sub>Team Member</sub></td>
  </tr>
</table>
 
| Member | Role |
|---|---|
| **Hazem Mohamed** | Team Leader |
| **Rania Salah** | Team Member |
| **Mohamed Hany** | Team Member |
| **Abdel Rahman Shafey** | Team Member |
| **Othman Mohamed** | Team Member |
| **Ziad Assem** | Team Member |
 
</div>
 
---
 
<div align="center">
 
<sub>Built with C# • .NET 8 • OpenTK • OpenGL 3.3 • ImGui — see [LICENSE.txt](LICENSE.txt)</sub>
 
</div>
 
