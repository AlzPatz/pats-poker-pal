using PatsPokerPal.App.Run;
using PatsPokerPal.App.Tools;
using PatsPokerPal.App.Ui;
using Yak2D;

namespace PatsPokerPal.App;

/// <summary>Asset locations, relative to the output folder (Program sets it as the current directory).</summary>
public static class AssetPaths
{
    public const string TextureRoot = "Assets";
    public const string FontFolder = "Assets/Fonts";
    public const string CardsTexture = "Cards/cards";
    public const string CardsJson = "Assets/Cards/cards.json";
}

/// <summary>
/// The Yak2D application. With a mock state chosen (<see cref="CaptureSettings.State"/>) it builds that state with
/// real engine results before the first frame, freezes it and takes no input. Otherwise it is the live app: each
/// fixed update reads the mouse and keys (and the scripted input, if any) through <see cref="InputController"/>,
/// keeps the engine run in step through <see cref="EngineHost"/>, and rebuilds the scene when the view model
/// changes. Every frame paints the scene's draw ops at window resolution. In check mode it saves a frame as
/// &lt;shot dir&gt;/state-&lt;x&gt;.png and can exit after it.
/// </summary>
public sealed class PokerPalApp : IApplication
{
    public const string WindowTitle = "Pat's Poker Pal";

    /// <summary>Fixed updates per second (the startup config's step), for the input clock.</summary>
    public const double TicksPerSecond = 60.0;

    private readonly CaptureSettings _settings;
    private readonly FontSet _metrics;
    private readonly CardAtlas _atlas;
    private readonly SceneBuilder _builder;
    private readonly EngineHost? _host;
    private readonly InputScript _script = InputScript.Empty;
    private Scene _scene;
    private ViewModel _sceneViewModel;
    private int _ticks;
    private HitTarget? _lastPointerTarget;

    private Painter? _painter;
    private ITexture? _cards;
    private IDrawStage? _stage;
    private ICamera2D? _camera;
    private IRenderTarget? _frame;
    private ISurfaceCopyStage? _copyStage;
    private int _width;
    private int _height;
    private bool _resizePending;
    private bool _minimumSizeTried;
    private int _renders;
    private bool _shotRequested;
    private volatile bool _shotDone;

    private readonly string _placementPath;
    private readonly bool _persists;
    private OpenPlan? _plan;
    private (int Width, int Height) _minSize = (WindowLayout.MinWidth, WindowLayout.MinHeight);
    private PixelRect? _normalRect;
    private bool _maximised;
    private DisplayState _previousState = DisplayState.Normal;
    private int _settleFrames;

    /// <param name="settings">The capture / check settings.</param>
    /// <param name="placementPath">Where the window placement is kept; defaults to <see cref="WindowPlacement.DefaultPath"/>.</param>
    public PokerPalApp(CaptureSettings settings, string? placementPath = null)
    {
        _settings = settings;
        _placementPath = placementPath ?? WindowPlacement.DefaultPath();
        _persists = PersistsPlacement(settings);
        _metrics = FontSet.Load(AssetPaths.FontFolder);
        _atlas = CardAtlas.Load(AssetPaths.CardsJson);
        _builder = new SceneBuilder(_metrics);
        if (settings.State is char state)
        {
            // Capture mode: a frozen mock state, no input and no live engine.
            ViewModel = MockStates.Build(state);
        }
        else
        {
            // Live: state a's empty deal (vs 1, You 1 selected); the host starts the run on the first update.
            ViewModel = MockStates.Deal('a');
            _host = new EngineHost(setup => new OddsEngineRun(new PatsPokerPal.Engine.OddsEngine(setup)));
            _script = InputScript.Parse(settings.InputScript);
        }

        _sceneViewModel = ViewModel;
        _scene = _builder.BuildScene(ViewModel);
    }

    public ViewModel ViewModel { get; private set; }

    /// <summary>
    /// Whether the window placement file is read at startup and written at shutdown: only for the live app, never
    /// in check mode (forced window size or a shot dir) or when capturing a mock state.
    /// </summary>
    internal static bool PersistsPlacement(CaptureSettings settings) => !settings.IsCheckMode && settings.State is null;

    public StartupConfig Configure()
    {
        if (_settings.WindowWidth is int w && _settings.WindowHeight is int h)
        {
            return BuildConfig(w, h);
        }

        if (_settings.IsCheckMode)
        {
            return BuildConfig(WindowLayout.VirtualWidth, WindowLayout.VirtualHeight);
        }

        var bounds = SdlWindow.AllUsableBounds();
        var saved = _persists ? WindowPlacement.Load(_placementPath) : null;
        var plan = WindowPlacement.Plan(saved, bounds);
        _plan = plan;
        if (plan.DisplayIndex < bounds.Count)
        {
            var u = bounds[plan.DisplayIndex];
            _minSize = WindowLayout.MinSize(u.Width, u.Height);
        }

        return BuildConfig(plan.Width, plan.Height, plan.DisplayIndex);
    }

    /// <summary>The startup config for a window size, centred on a display (pure, so tests can check it).</summary>
    public static StartupConfig BuildConfig(int width, int height, int displayIndex = 0) => new()
    {
        WindowTitle = WindowTitle,
        WindowIsResizable = true,
        WindowPositionX = SdlWindow.Centred(displayIndex),
        WindowPositionY = SdlWindow.Centred(displayIndex),

        // ushort converts implicitly to both int and uint, whichever the property is.
        WindowWidth = (ushort)Math.Clamp(width, 1, ushort.MaxValue),
        WindowHeight = (ushort)Math.Clamp(height, 1, ushort.MaxValue),
        TextureFolderRootName = AssetPaths.TextureRoot,
        FontFolder = AssetPaths.FontFolder,
        SyncToVerticalBlank = true,

        // Playbook §7.1: leaving these at their defaults gives Update a dt of 0 forever.
        UpdatePeriodType = UpdatePeriod.Fixed,
        FixedOrSmallestUpdateTimeStepInSeconds = 1f / 60f,
        ProcessFractionalUpdatesBeforeDraw = false,
        RequireAtleastOneUpdatePerDraw = false,
    };

    public void OnStartup()
    {
    }

    public void ProcessMessage(FrameworkMessage msg, IServices yak)
    {
        if (msg == FrameworkMessage.SwapChainFramebufferReCreated)
        {
            _resizePending = true;
        }
    }

    public bool CreateResources(IServices yak)
    {
        var fonts = new Dictionary<string, IFont>(StringComparer.Ordinal)
        {
            [FontNames.Sans400] = yak.Fonts.LoadFont("pp_sans400", AssetSourceEnum.File),
            [FontNames.Sans600] = yak.Fonts.LoadFont("pp_sans600", AssetSourceEnum.File),
            [FontNames.Sans700] = yak.Fonts.LoadFont("pp_sans700", AssetSourceEnum.File),
            [FontNames.Mono500] = yak.Fonts.LoadFont("pp_mono500", AssetSourceEnum.File),
            [FontNames.Mono600] = yak.Fonts.LoadFont("pp_mono600", AssetSourceEnum.File),
        };
        _cards = yak.Surfaces.LoadTexture(AssetPaths.CardsTexture, AssetSourceEnum.File);
        _painter = new Painter(_atlas, new TextHelper(_metrics, fonts));
        _stage = yak.Stages.CreateDrawStage(true, BlendState.Alpha);

        _width = Math.Max(1, Convert.ToInt32(yak.Display.WindowResolutionWidth));
        _height = Math.Max(1, Convert.ToInt32(yak.Display.WindowResolutionHeight));
        _camera = yak.Cameras.CreateCamera2D((uint)_width, (uint)_height, 1f);
        _frame = null;
        _copyStage = null;
        CreateFrameTargets(yak);
        return true;
    }

    /// <summary>
    /// A window-sized target the frame is drawn into and copied 1:1 to the window (no upscale): the Yak2D
    /// reference says CopySurfaceData can't read the window's swapchain, and the shot reads this target.
    /// </summary>
    private void CreateFrameTargets(IServices yak)
    {
        if (_frame is not null)
        {
            yak.Surfaces.DestroySurface(_frame.Id);
        }

        if (_copyStage is not null)
        {
            yak.Stages.DestroyStage(_copyStage.Id);
        }

        _frame = yak.Surfaces.CreateRenderTarget((uint)_width, (uint)_height, true, SamplerType.Point, 1);
        _copyStage = yak.Stages.CreateSurfaceCopyDataStage((uint)_width, (uint)_height, OnFrameCopied, false);
        if (_camera is not null)
        {
            yak.Cameras.SetCamera2DVirtualResolution(_camera, (uint)_width, (uint)_height);
        }
    }

    public bool Update(IServices yak, float timeSinceLastUpdateSeconds)
    {
        if (_host is not null)
        {
            UpdateLive(yak);
        }

        return !(_shotDone && _settings.ShotExit);
    }

    /// <summary>
    /// One live fixed update: pointer hover, click, drag and release, keys, this tick's scripted steps, the entry-error clock and
    /// the engine host, in that order. The *ThisFrame input calls are only valid here, not in Drawing.
    /// </summary>
    private void UpdateLive(IServices yak)
    {
        _ticks++;
        double now = _ticks / TicksPerSecond;
        var vm = ViewModel;
        var input = yak.Input;

        // Pointer: window px → virtual; nothing in the bands. Hover follows the real pointer only when the target
        // under it changes, so a scripted move isn't undone by a cursor resting over the window.
        var fit = WindowLayout.Fit(_width > 0 ? _width : WindowLayout.VirtualWidth, _height > 0 ? _height : WindowLayout.VirtualHeight);
        var mouse = input.MousePosition;
        bool inside = fit.TryToVirtual(mouse.X, mouse.Y, out float vx, out float vy);
        var target = inside ? SceneFor(vm).HitAt(vx, vy) : HitTarget.None;
        if (_lastPointerTarget != target)
        {
            _lastPointerTarget = target;
            vm = InputController.Hover(vm, target);
        }

        if (inside && input.WasMousePressedThisFrame(MouseButton.Left))
        {
            vm = InputController.Click(InputController.Hover(vm, target), target, now);
        }
        else if (inside && input.IsMouseCurrentlyPressed(MouseButton.Left))
        {
            // Held after a click on a range cell or the bluff slider: paint cells / move the slider.
            vm = InputController.Drag(vm, target);
        }

        if (input.WasMouseReleasedThisFrame(MouseButton.Left))
        {
            vm = InputController.Release(vm);
        }

        bool shift = input.IsKeyCurrentlyPressed(KeyCode.ShiftLeft) || input.IsKeyCurrentlyPressed(KeyCode.ShiftRight);
        bool ctrl = input.IsKeyCurrentlyPressed(KeyCode.ControlLeft) || input.IsKeyCurrentlyPressed(KeyCode.ControlRight);
        var pressed = input.KeysPressedThisFrame();
        foreach (var e in KeyMap.Events(pressed, shift, ctrl))
        {
            vm = e.Key is InputKey key
                ? InputController.Key(vm, key, now)
                : InputController.Type(vm, e.Char!.Value, now);
        }

        // Window keys: F11 / Alt+Enter toggle borderless fullscreen, Esc leaves it.
        bool alt = input.IsKeyCurrentlyPressed(KeyCode.AltLeft) || input.IsKeyCurrentlyPressed(KeyCode.AltRight);
        foreach (var cmd in KeyMap.WindowCommands(pressed, alt))
        {
            if (FullscreenPolicy.Target(yak.Display.DisplayState, cmd) is { } displayTarget)
            {
                yak.Display.SetDisplayState(displayTarget);
            }
        }

        foreach (var step in _script.At(_ticks))
        {
            vm = ApplyScript(vm, step.Action, now);
        }

        vm = InputController.Tick(vm, now);
        vm = _host!.Tick(vm);
        ViewModel = vm;
        _scene = SceneFor(vm);
    }

    private ViewModel ApplyScript(ViewModel vm, ScriptAction action, double now)
    {
        switch (action)
        {
            case ScriptMove m:
                return InputController.Hover(vm, SceneFor(vm).HitAt(m.X, m.Y));
            case ScriptClick c:
            {
                var target = SceneFor(vm).HitAt(c.X, c.Y);
                return InputController.Click(InputController.Hover(vm, target), target, now);
            }

            case ScriptKey k:
                return InputController.Key(vm, k.Key, now);
            case ScriptText t:
                return InputController.Type(vm, t.Text, now);
            default:
                return vm;
        }
    }

    /// <summary>The scene for a view model, rebuilt only when the view model is a different instance.</summary>
    private Scene SceneFor(ViewModel vm)
    {
        if (!ReferenceEquals(vm, _sceneViewModel))
        {
            _sceneViewModel = vm;
            _scene = _builder.BuildScene(vm);
        }

        return _scene;
    }

    public void PreDrawing(IServices yak, float timeSinceLastDrawSeconds, float timeSinceLastUpdateSeconds)
    {
        int w = Math.Max(1, Convert.ToInt32(yak.Display.WindowResolutionWidth));
        int h = Math.Max(1, Convert.ToInt32(yak.Display.WindowResolutionHeight));
        if (_resizePending || w != _width || h != _height)
        {
            _resizePending = false;
            _width = w;
            _height = h;
            CreateFrameTargets(yak);
        }

        if (!_minimumSizeTried && !_settings.IsCheckMode)
        {
            // One shot: the minimum for the display the window opened on, then the saved position (set here, not
            // in the startup config, so it doesn't drift by the title bar each run), then maximise.
            _minimumSizeTried = true;
            _previousState = yak.Display.DisplayState;
            SdlWindow.TrySetMinimumSize(_minSize.Width, _minSize.Height);
            if (_plan is { } p)
            {
                if (p.RestorePosition is { } pos)
                {
                    yak.Display.WindowPositionX = pos.X;
                    yak.Display.WindowPositionY = pos.Y;
                    _normalRect = new PixelRect(pos.X, pos.Y, p.Width, p.Height);
                }

                _maximised = p.Maximise;
                if (p.Maximise)
                {
                    yak.Display.SetDisplayState(DisplayState.Maximised);
                }
            }
        }
        else if (!_settings.IsCheckMode)
        {
            // Leaving fullscreen into a normal window: put it back at the last normal position (the platform would
            // restore it a title bar lower), then hold its position and size there for a settle period because the
            // window manager can move or resize it again a few frames later. Don't record the live rect meanwhile.
            var st = yak.Display.DisplayState;
            var restoreAt = WindowPlacement.AfterStateChange(_previousState, st, _normalRect);
            _previousState = st;
            if (st != DisplayState.Normal)
            {
                _settleFrames = 0;
            }

            if (restoreAt is { } at)
            {
                yak.Display.WindowPositionX = at.X;
                yak.Display.WindowPositionY = at.Y;
                _settleFrames = WindowPlacement.SettleFrames;
            }
            else if (_settleFrames > 0 && _normalRect is { } target)
            {
                _settleFrames--;
                var live = new PixelRect(
                    Convert.ToInt32(yak.Display.WindowPositionX), Convert.ToInt32(yak.Display.WindowPositionY), w, h);
                var (setPosition, setSize) = WindowPlacement.SettleStep(live, target);
                if (setPosition)
                {
                    yak.Display.WindowPositionX = target.X;
                    yak.Display.WindowPositionY = target.Y;
                }

                if (setSize)
                {
                    yak.Display.SetWindowResolution((uint)target.Width, (uint)target.Height);
                }
            }
            else if (_persists && st == DisplayState.Normal)
            {
                // Track the last normal-state rect and the maximised flag; fullscreen leaves both as they were.
                _normalRect = new PixelRect(
                    Convert.ToInt32(yak.Display.WindowPositionX), Convert.ToInt32(yak.Display.WindowPositionY), w, h);
            }

            if (_persists && (st == DisplayState.Normal || st == DisplayState.Maximised))
            {
                _maximised = st == DisplayState.Maximised;
            }
        }
    }

    public void Drawing(IDrawing draw, IFps fps, IInput input, ICoordinateTransforms transforms,
        float timeSinceLastDrawSeconds, float timeSinceLastUpdateSeconds)
    {
        if (_painter is null || _stage is null || _cards is null)
        {
            return;
        }

        _painter.Paint(draw, _stage, _cards, _scene.Ops, _width, _height);
    }

    public void Rendering(IRenderQueue q, IRenderTarget windowRenderTarget)
    {
        if (_stage is null || _camera is null || _frame is null || _copyStage is null)
        {
            return;
        }

        var bg = Painter.ToColour(Theme.Bg);
        q.ClearColour(_frame, bg);
        q.ClearDepth(_frame);
        q.Draw(_stage, _camera, _frame);
        q.ClearColour(windowRenderTarget, bg);
        q.ClearDepth(windowRenderTarget);
        q.Copy(_frame.Id, windowRenderTarget.Id);

        // The shot reads the second rendered frame: the first full frame has been presented by then. With an input
        // script it also waits until the last scripted tick has run (LastTick is −1 without one, so no change).
        _renders++;
        if (_settings.WantsShot && !_shotRequested && _renders >= 2 && _ticks > _script.LastTick)
        {
            _shotRequested = true;
            q.CopySurfaceData(_copyStage.Id, _frame.Id);
        }
    }

    private void OnFrameCopied(TextureData data)
    {
        try
        {
            string path = _settings.ShotPath(_settings.ShotDir!);
            FrameCapture.Write(path, Convert.ToInt32(data.Width), Convert.ToInt32(data.Height), data.Pixels);
            Console.WriteLine($"Pat's Poker Pal: wrote {path}");
        }
        catch (Exception e)
        {
            Console.Error.WriteLine($"Pat's Poker Pal: frame capture failed: {e.Message}");
        }
        finally
        {
            _shotDone = true;
        }
    }

    public void Shutdown()
    {
        if (_persists && _normalRect is { } r)
        {
            // Save never throws; a failed write just means the next run opens centred.
            WindowPlacement.Save(_placementPath, new WindowPlacement(r.X, r.Y, r.Width, r.Height, _maximised));
        }

        _host?.Dispose();
    }
}
