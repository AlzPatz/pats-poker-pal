using PatsPokerPal.App;
using PatsPokerPal.App.Tools;

// Yak2D resolves FontFolder / TextureFolderRootName against the current directory (playbook §4), so run from the
// output folder whatever directory the app was started from.
Directory.SetCurrentDirectory(AppContext.BaseDirectory);
// Before anything starts SDL video: per-monitor DPI on Windows (ignored elsewhere).
SdlWindow.PreferPerMonitorDpi();
var settings = CaptureSettings.FromEnvironment();
Yak2D.Launcher.Run(new PokerPalApp(settings));
