
using System.Diagnostics;
using Egodystonic.TinyFFR;
using Egodystonic.TinyFFR.Environment.Input;
using Egodystonic.TinyFFR.Environment.Local;
using Egodystonic.TinyFFR.Factory.Local;
using Egodystonic.TinyFFR.World;
using ZLinq;

[assembly: ZLinqDropIn("ZLinq", DropInGenerateTypes.Everything)]

// The factory object is used to create all other resources
using var factory = new LocalTinyFfrFactory();

// Create a cuboid mesh and load an instance of it in to the world with a test material
using var mesh = factory.AssetLoader.MeshBuilder.CreateMesh(new Cuboid(1f)); // 1m cube
using var instance = factory.ObjectBuilder.CreateModelInstance(
    mesh, 
    factory.AssetLoader.MaterialBuilder.TestMaterial
);

// Create a light to illuminate the cube
using PointLight light = factory.LightBuilder.CreatePointLight(Location.Origin);
light.Brightness = 3;
light.Color = ColorVect.RandomOpaque();
light.CastsShadows = false;
light.MaxIlluminationRadius = 6;

// Create a window to render to, 
// a scene to render, 
// a camera to capture the scene, 
// and a renderer to render it all

using var window = factory.WindowBuilder.CreateWindow(factory.DisplayDiscoverer.Primary!.Value);
using var scene = factory.SceneBuilder.CreateScene();
using var camera = factory.CameraBuilder.CreateCamera(new Location(0, 0, -13f));
using var renderer = factory.RendererBuilder.CreateRenderer(scene, camera, window);

window.SetTitle("TinyFFR Test Window");

//factory.ObjectBuilder.

// Add the cube instance and light to the scene
scene.Add(instance);
//scene.Add(light);

// Put the cube 2m in front of the camera
instance.SetPosition(new Location(0f, 0f, 2f));

var things = new List<ModelInstance>(50_000);

var random = new Random();
var timer = Stopwatch.StartNew();
for (int i = 0; i < 1; i++)
{
    // Random position within a 10m cube
    float x = (float)(random.NextDouble() * 10.0 - 5.0);
    float y = (float)(random.NextDouble() * 10.0 - 5.0);
    float z = (float)(random.NextDouble() * 10.0 - 5.0);
    Vect pos = new Vect(x, y, z);
    
    // Random rotation
    Rotation rot = Rotation.Random();
    
    // Random scale
    Vect scale = Vect.Random(new Vect(0.05f), new Vect(0.2f));

    Transform trs = new Transform(pos, rot, scale);
    
    var thing = factory.ObjectBuilder.CreateModelInstance(mesh, factory.AssetLoader.MaterialBuilder.TestMaterial, trs);
    things.Add(thing);
}
timer.Stop();
Console.WriteLine($"Created {things.Count} instances in {timer.ElapsedMilliseconds}ms");

// Add all the instances to the scene
timer.Restart();
foreach (var thing in things)
{
    scene.Add(thing);
}
timer.Stop();
Console.WriteLine($"Added {things.Count} instances to the scene in {timer.ElapsedMilliseconds}ms");

// Keep rendering at 60Hz until the user closes the window
using var loop = factory.ApplicationLoopBuilder.CreateLoop(null, true, "TinyFFR Test Loop");

Span<double> frameTimes = stackalloc double[30];
int frameIndex = 0;

while (!loop.Input.UserQuitRequested)
{
    double dt = loop.IterateOnce().TotalSeconds;
    
    frameTimes[frameIndex] = dt;
    frameIndex = (frameIndex + 1) % frameTimes.Length;
    
    // If we're holding space down, rotate the cube
    if (loop.Input.KeyboardAndMouse.KeyIsCurrentlyDown(KeyboardOrMouseKey.Space))
    {
        instance.RotateBy(new Rotation(angle: 90f, axis: Direction.Down) * (float)dt);
    }
    
    // Move camera forwards and backwards with W and S
    if (loop.Input.KeyboardAndMouse.KeyIsCurrentlyDown(KeyboardOrMouseKey.W))
    {
        camera.MoveBy(new Vect(0f, 0f, 5f * (float)dt));
    }
    if (loop.Input.KeyboardAndMouse.KeyIsCurrentlyDown(KeyboardOrMouseKey.S))
    {
        camera.MoveBy(new Vect(0f, 0f, -5f * (float)dt));
    }

    if (loop.Input.KeyboardAndMouse.KeyWasPressedThisIteration(KeyboardOrMouseKey.F11))
    {
        // Toggle fullscreen.
        if (window.FullscreenStyle != WindowFullscreenStyle.NotFullscreen)
        {
            window.SetFullscreenStyle(WindowFullscreenStyle.NotFullscreen);
            window.SetSize(new XYPair<int>(1920, 1080));
        }
        else
        {
            Console.WriteLine($"Switching to fullscreen at {window.Display.HighestSupportedResolutionMode.Resolution} on {window.Display.GetNameAsNewStringObject()}");
            window.SetSize(window.Display.HighestSupportedResolutionMode.Resolution);
            window.SetFullscreenStyle(WindowFullscreenStyle.FullscreenBorderless);
        }
    }
    
    double fps = 1.0 / frameTimes.Average();
    window.SetTitle($"FPS: {fps:F0}, Resolution: {window.Size}, Fullscreen: {window.FullscreenStyle}"); 

    renderer.Render();
}