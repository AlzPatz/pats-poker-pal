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
/// The Yak2D application: builds the view model (a mock state with real engine results) before the first frame,
/// turns it into draw ops once, and paints them every frame at window resolution. In check mode it saves the
/// first full frame as &lt;shot dir&gt;/state-&lt;x&gt;.png and can exit after it (see <see cref="CaptureSettings"/>).
/// </summary>
public sealed class PokerPalApp : IApplication
{
    public const string WindowTitle = "Pat's Poker Pal";

    private readonly CaptureSettings _settings;
    private readonly FontSet _metrics;
    private readonly CardAtlas _atlas;
    private readonly IReadOnlyList<DrawOp> _ops;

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

    public PokerPalApp(CaptureSettings settings)
    {
        _settings = settings;
        _metrics = FontSet.Load(AssetPaths.FontFolder);
        _atlas = CardAtlas.Load(AssetPaths.CardsJson);
        ViewModel = MockStates.Build(settings.ShownState);
        _ops = new SceneBuilder(_metrics).Build(ViewModel);
    }

    public ViewModel ViewModel { get; }

    public StartupConfig Configure()
    {
        int width, height;
        if (_settings.WindowWidth is int w && _settings.WindowHeight is int h)
        {
            (width, height) = (w, h);
        }
        else if (_settings.IsCheckMode)
        {
            (width, height) = (WindowLayout.VirtualWidth, WindowLayout.VirtualHeight);
        }
        else
        {
            var usable = SdlWindow.UsableBounds();
            (width, height) = usable is { } u
                ? WindowLayout.DefaultSize(u.Width, u.Height)
                : (WindowLayout.VirtualWidth, WindowLayout.VirtualHeight);
        }

        return BuildConfig(width, height);
    }

    /// <summary>The startup config for a window size (pure, so tests can check it).</summary>
    public static StartupConfig BuildConfig(int width, int height) => new()
    {
        WindowTitle = WindowTitle,
        WindowIsResizable = true,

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

    public bool Update(IServices yak, float timeSinceLastUpdateSeconds) => !(_shotDone && _settings.ShotExit);

    public void PreDrawing(IServices yak, float timeSinceLastDrawSeconds, float timeSinceLastUpdateSeconds)
    {
        if (!_minimumSizeTried && !_settings.IsCheckMode)
        {
            _minimumSizeTried = true;
            SdlWindow.TrySetMinimumSize(WindowLayout.MinWidth, WindowLayout.MinHeight);
        }

        int w = Math.Max(1, Convert.ToInt32(yak.Display.WindowResolutionWidth));
        int h = Math.Max(1, Convert.ToInt32(yak.Display.WindowResolutionHeight));
        if (_resizePending || w != _width || h != _height)
        {
            _resizePending = false;
            _width = w;
            _height = h;
            CreateFrameTargets(yak);
        }
    }

    public void Drawing(IDrawing draw, IFps fps, IInput input, ICoordinateTransforms transforms,
        float timeSinceLastDrawSeconds, float timeSinceLastUpdateSeconds)
    {
        if (_painter is null || _stage is null || _cards is null)
        {
            return;
        }

        _painter.Paint(draw, _stage, _cards, _ops, _width, _height);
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

        // The shot reads the second rendered frame: the first full frame has been presented by then.
        _renders++;
        if (_settings.WantsShot && !_shotRequested && _renders >= 2)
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
    }
}
