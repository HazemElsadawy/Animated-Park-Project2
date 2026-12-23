
<div align="center">

<table>
  <tr>
    <td align="center" style="padding: 10px; border: 2px solid #00C2FF; border-radius: 12px; background-color: #0d1117;">
      <img src="./Project.PNG" alt="Animated Park Project — C# • .NET 8 • OpenTK • OpenGL 3.3 • ImGui" width="100%" />
    </td>
  </tr>
</table>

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

<br />

[![Features](https://img.shields.io/badge/Features-1b2a38?style=for-the-badge&logo=sparkles&logoColor=00C2FF)](#features)
[![Requirements](https://img.shields.io/badge/Requirements-1b2a38?style=for-the-badge&logo=checkmarx&logoColor=7cff6b)](#requirements)
[![Build & Run](https://img.shields.io/badge/Build%20%26%20Run-1b2a38?style=for-the-badge&logo=rocket&logoColor=f7b500)](#build-and-run)
[![Controls](https://img.shields.io/badge/Controls-1b2a38?style=for-the-badge&logo=gamepad&logoColor=00C2FF)](#controls)
[![Layout](https://img.shields.io/badge/Layout-1b2a38?style=for-the-badge&logo=folder&logoColor=f7b500)](#project-layout)
[![Dependencies](https://img.shields.io/badge/Dependencies-1b2a38?style=for-the-badge&logo=nuget&logoColor=00C2FF)](#dependencies)
[![Docs](https://img.shields.io/badge/Docs-1b2a38?style=for-the-badge&logo=readthedocs&logoColor=7cff6b)](#further-documentation)
[![Team](https://img.shields.io/badge/Team-1b2a38?style=for-the-badge&logo=githubsponsors&logoColor=f7b500)](#project-team)

</div>

---

## 📸 At a Glance

<div align="center">

<table>
  <tr>
    <td align="center"><sub>WINDOW</sub><br /><b><code>1000 × 600</code></b></td>
    <td align="center"><sub>LOGICAL SPACE</sub><br /><b><code>800 × 600</code></b></td>
    <td align="center"><sub>VIEWPORT</sub><br /><b><code>4:3</code></b></td>
    <td align="center"><sub>GRAPHICS API</sub><br /><b><code>OpenGL 3.3</code></b></td>
  </tr>
</table>

</div>

> [!NOTE]
> The park lives in an **800 × 600 logical coordinate space**, rendered inside a **1000 × 600** window created by `Program.cs`. The scene keeps a **4:3 viewport** no matter how the window is resized.

---

## ✨ Features

<table>
  <tr>
    <td width="50%" valign="top">
      <h3>🌗 Day / Night Sky</h3>
      Day and night backgrounds, with clouds that move across the sky.
    </td>
    <td width="50%" valign="top">
      <h3>🎡 Animated Rides</h3>
      An animated Ferris wheel, carousel, flag, and balloons.
    </td>
  </tr>
  <tr>
    <td width="50%" valign="top">
      <h3>🎆 Night Effects</h3>
      Festival lights and fireworks that are shown in night mode.
    </td>
    <td width="50%" valign="top">
      <h3>🎛️ Per-Animation Controls</h3>
      Per-animation play/pause and speed controls, plus visibility switches.
    </td>
  </tr>
  <tr>
    <td width="50%" valign="top">
      <h3>⏯️ Global Playback &amp; Reset</h3>
      A global pause, animation reset, and reset-all option.
    </td>
    <td width="50%" valign="top">
      <h3>🖼️ 4:3 Responsive Viewport</h3>
      A 4:3 scene viewport that preserves the scene proportions as the window is resized.
    </td>
  </tr>
</table>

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

### ⌨️ Keyboard shortcuts

| Input | Action |
|---|---|
| <kbd>Space</kbd> | Pause or resume the Ferris wheel |
| <kbd>Up</kbd> / <kbd>+</kbd> | Increase Ferris wheel speed |
| <kbd>Down</kbd> / <kbd>-</kbd> | Decrease Ferris wheel speed |
| <kbd>R</kbd> | Reset animation state and animation speeds |
| <kbd>D</kbd> | Toggle day/night mode |
| <kbd>F1</kbd> | Hide or show the control panel |
| <kbd>Esc</kbd> | Close the application |

### 🎛️ ImGui control panel

| Control | What it does |
|---|---|
| ⏯️ Play/pause switches | Start or stop each animated element |
| 🎚️ Speed sliders | Adjust the speed of each animated element |
| 👁️ Visibility switches | Show or hide scene elements |
| ⏸️ Global pause | Pause every animation at once |
| 🔄 Reset buttons | Reset animations or everything |

> [!TIP]
> Press <kbd>F1</kbd> to hide or show the control panel, and <kbd>D</kbd> to switch to night mode and see the festival lights and fireworks.

---

## 🗂️ Project layout

```text
GraphicsScene.csproj
Program.cs
├── Core/
├── Objects/
├── Shaders/
├── UI/
└── Docs/
```

| Path | Responsibility |
|---|---|
| `Core/` | Window lifecycle and OpenGL shader handling |
| `Objects/` | Park scene elements, shape geometry, and GPU meshes |
| `Shaders/` | OpenGL vertex and fragment shaders |
| `UI/` | ImGui controller and reusable control widgets |
| `Docs/` | Architecture and team setup notes |
| `Program.cs` | Application entry point and window configuration |

### 🧩 Architecture and data flow

Scene objects build their geometry as meshes and draw through the shared shader. `ParkWindow` owns scene setup, animation updates, draw order, and resource cleanup. The UI stores control state, which `ParkWindow` applies to the scene.

```mermaid
flowchart LR
    UI["🎛️ UI (ImGui)"] --> CS["Control State"]
    CS -->|applied by| PW["🪟 ParkWindow"]
    PW -->|setup · updates · draw order · cleanup| SO["🎡 Scene Objects (Meshes)"]
    SO -->|draw through| SH["🖍️ Shared OpenGL Shaders"]

    classDef ui fill:#1b2a38,stroke:#00c2ff,color:#e6f4ff;
    classDef core fill:#1b2a38,stroke:#f7b500,color:#fff6dd;
    classDef gpu fill:#1b2a38,stroke:#7cff6b,color:#eaffe6;
    class UI,CS ui;
    class PW core;
    class SO,SH gpu;
```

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
      <br />
      <h3>👑 Hazem Mohamed</h3>
      <b>Team Leader</b>
      <br /><br />
    </td>
  </tr>
  <tr>
    <td align="center" width="20%"><br /><b>Rania Salah</b><br /><sub>Team Member</sub><br /><br /></td>
    <td align="center" width="20%"><br /><b>Mohamed Hany</b><br /><sub>Team Member</sub><br /><br /></td>
    <td align="center" width="20%"><br /><b>Abdel Rahman Shafey</b><br /><sub>Team Member</sub><br /><br /></td>
    <td align="center" width="20%"><br /><b>Othman Mohamed</b><br /><sub>Team Member</sub><br /><br /></td>
    <td align="center" width="20%"><br /><b>Ziad Assem</b><br /><sub>Team Member</sub><br /><br /></td>
  </tr>
</table>

</div>

---

<div align="center">

<sub>Built with C# • .NET 8 • OpenTK • OpenGL 3.3 • ImGui — see <a href="LICENSE.txt">LICENSE.txt</a></sub>

</div>
