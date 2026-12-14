
<div align="center">

<!-- Place the showcase banner at: ./assets/readme-banner.png -->
<img src="./assets/readme-banner.png" alt="Animated Park Project — C# • .NET 8 • OpenTK • OpenGL 3.3 • ImGui" width="100%" />

<br />

# 🎡 ANIMATED PARK PROJECT

*Real-Time 2D Amusement Park Scene & ImGui Controls in C# • .NET 8 • OpenTK • OpenGL 3.3*

<br />

![C#](https://img.shields.io/badge/C%23-512BD4?style=for-the-badge&logo=csharp&logoColor=white)
![.NET 8](https://img.shields.io/badge/.NET-8-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)
![OpenTK](https://img.shields.io/badge/OpenTK-4.8.2-00C2FF?style=for-the-badge)
![OpenGL](https://img.shields.io/badge/OpenGL-3.3-5586A4?style=for-the-badge&logo=opengl&logoColor=white)
![ImGui.NET](https://img.shields.io/badge/ImGui.NET-1.91.6.1-F7B500?style=for-the-badge)

![Window](https://img.shields.io/badge/Window-1000%20%C3%97%20600-111A22?style=flat-square)
![Logical Space](https://img.shields.io/badge/Logical%20Space-800%20%C3%97%20600-111A22?style=flat-square)
![Viewport](https://img.shields.io/badge/Viewport-4%3A3-111A22?style=flat-square)

<br />

[✨ Highlights](#-highlights) · [📋 Requirements](#-requirements) · [🚀 Build & Run](#-build-and-run) · [🎮 Controls](#-controls) · [🗂️ Project Layout](#️-project-layout) · [📦 Dependencies](#-dependencies) · [📚 Docs](#-further-documentation) · [👥 Team](#-project-team)

</div>

---

## 👋 HELLO, PARK!

*A small animated amusement park scene built with C#, .NET 8, OpenTK, and OpenGL 3.3.*

The application opens a resizable desktop window with a 2D park scene and an ImGui control panel.

> [!NOTE]
> 📐 **1000 × 600** window · 🧭 **800 × 600** logical coordinate space · 🖼️ **4:3** viewport

---

## ✨ Highlights

- 🌗 Day and night backgrounds, with clouds that move across the sky.
- 🎡 An animated Ferris wheel, carousel, flag, and balloons.
- 🎆 Festival lights and fireworks that are shown in night mode.
- 🎛️ Per-animation play/pause and speed controls, plus visibility switches.
- ⏯️ A global pause, animation reset, and reset-all option.
- 🖼️ A 4:3 scene viewport that preserves the scene proportions as the window is resized.

---

## 📋 Requirements

| | Requirement |
|---|---|
| 🧰 | .NET 8 SDK |
| 🖥️ | A graphics driver that supports OpenGL 3.3 |

---

## 🚀 Build and Run

From the repository root:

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

### ⌨️ Keyboard

| Input | Action |
|---|---|
| <kbd>Space</kbd> | Pause or resume the Ferris wheel |
| <kbd>Up</kbd> / <kbd>+</kbd> | Increase Ferris wheel speed |
| <kbd>Down</kbd> / <kbd>-</kbd> | Decrease Ferris wheel speed |
| <kbd>R</kbd> | Reset animation state and animation speeds |
| <kbd>D</kbd> | Toggle day/night mode |
| <kbd>F1</kbd> | Hide or show the control panel |
| <kbd>Esc</kbd> | Close the application |

### 🎛️ ImGui Control Panel

- ⏯️ Play/pause switches and 🎚️ speed sliders for each animated element
- 👁️ Visibility switches
- ⏸️ A global pause
- 🔄 Reset buttons

---

## 🗂️ Project Layout

| Path | Responsibility |
|---|---|
| 📁 `Core/` | Window lifecycle and OpenGL shader handling |
| 📁 `Objects/` | Park scene elements, shape geometry, and GPU meshes |
| 📁 `Shaders/` | OpenGL vertex and fragment shaders |
| 📁 `UI/` | ImGui controller and reusable control widgets |
| 📁 `Docs/` | Architecture and team setup notes |
| 📄 `Program.cs` | Application entry point and window configuration |

### 🧩 Architecture Flow

Scene objects build their geometry as meshes and draw through the shared shader. `ParkWindow` owns scene setup, animation updates, draw order, and resource cleanup. The UI stores control state, which `ParkWindow` applies to the scene.

```mermaid
flowchart LR
    UI["🎛️ UI (ImGui)"] --> CS["Control State"]
    CS -->|applied by| PW["🪟 ParkWindow"]
    PW --> SO["🎡 Scene Objects (Meshes)"]
    SO -->|draw through| SH["🖍️ Shared Shader"]
```

---

## 📦 Dependencies

- 🧱 [OpenTK 4.8.2](https://www.nuget.org/packages/OpenTK/4.8.2) for the window and OpenGL bindings
- 🎛️ [ImGui.NET 1.91.6.1](https://www.nuget.org/packages/ImGui.NET/1.91.6.1) for the control panel

---

## 📚 Further Documentation

- 🏛️ [Architecture notes](Docs/ARCHITECTURE.md)
- 🤝 [Team setup guide](Docs/TEAM_SETUP.md)
- 📄 [License](LICENSE.txt)

---

## 👥 Project Team

<div align="center">

| Member | Role |
|---|---|
| 👑 **Hazem Mohamed** | Team Leader |
| **Rania Salah** | Team Member |
| **Mohamed Hany** | Team Member |
| **Abdel Rahman Shafey** | Team Member |
| **Othman Mohamed** | Team Member |
| **Ziad Assem** | Team Member |

</div>

---

<div align="center">

<sub>🎡 Built with C# • .NET 8 • OpenTK • OpenGL 3.3 • ImGui</sub>

</div>
