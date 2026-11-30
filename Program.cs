using Animated_Park_Project.Core;
using OpenTK.Mathematics;
using OpenTK.Windowing.Common;
using OpenTK.Windowing.Desktop;

var nativeSettings = new NativeWindowSettings
{
    ClientSize = new Vector2i(800, 600),
    Title = "Animated Park Project",
    APIVersion = new Version(3, 3),              // Modern OpenGL 3.3
    Profile = ContextProfile.Core,               // بدون دوال Legacy
    Flags = ContextFlags.ForwardCompatible,      // مطلوب على macOS
    NumberOfSamples = 4                          // تنعيم الحواف
};

using var window = new ParkWindow(GameWindowSettings.Default, nativeSettings);
window.Run();
