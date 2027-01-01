using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Navigation;

// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

using PinQuick.App.Services;

namespace PinQuick.App;

/// <summary>
/// Provides application-specific behavior to supplement the default Application class.
/// </summary>
public partial class App : Application
{
    /// <summary>
    /// The main application window. Use <c>App.Window</c> from any class that needs
    /// the window reference (for dialogs, pickers, interop, etc.).
    /// </summary>
    public static Window Window { get; private set; } = null!;

    /// <summary>
    /// The UI thread dispatcher. Use <c>App.DispatcherQueue</c> to marshal calls
    /// to the UI thread. Fully qualified to avoid CS0104 ambiguity with
    /// <see cref="Windows.System.DispatcherQueue"/>.
    /// </summary>
    public static Microsoft.UI.Dispatching.DispatcherQueue DispatcherQueue { get; private set; } = null!;

    /// <summary>
    /// The native window handle (HWND). Use for file pickers,
    /// <c>DataTransferManager</c>, and any WinRT interop that requires
    /// <c>InitializeWithWindow</c>.
    /// </summary>
    public static nint WindowHandle =>
        WinRT.Interop.WindowNative.GetWindowHandle(Window);

    private static AppServices? _services;

    /// <summary>
    /// Servisler ilk kullanımda oluşturulur. Statik alan başlatıcısında oluşturulsaydı
    /// veritabanı hatası, hata günlüğü bağlanmadan TypeInitializationException ile
    /// uygulamayı iz bırakmadan kapatırdı.
    /// </summary>
    public static AppServices Services => _services ??= new AppServices();

    private const string SingleInstanceMutexName = @"Local\PinQuick.SingleInstance";

    private static Mutex? _singleInstanceMutex;

    public App()
    {
        InitializeComponent();
        Loc.Language = AppSettings.Current.Language;
        UnhandledException += (s, e) =>
        {
            LogCrash(e.Exception);

            // Zaman uyumsuz handler'lar ve XAML kaynak hataları gibi kurtarılabilir
            // durumlarda uygulamanın çökmesini engelle (log yukarıda tutulur).
            e.Handled = true;
        };
    }

    protected override void OnLaunched(Microsoft.UI.Xaml.LaunchActivatedEventArgs args)
    {
        if (!TryAcquireSingleInstance())
        {
            return;
        }

        try
        {
            DispatcherQueue = Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread();
            Window = new MainWindow();
            Window.Activate();

            if (Window is MainWindow mainWindow)
            {
                mainWindow.InitializeNativeBridge();
            }

            _ = Task.Run(UpdateService.DeleteDownloads);
        }
        catch (Exception ex)
        {
            // Pencere kurulamazsa süreç arka planda boş/görünmez pencereyle açık kalmasın:
            // aksi halde tek örnek kilidi tutulur ve sonraki açılışlar "zaten çalışıyor" der.
            LogCrash(ex);
            try
            {
                MessageBoxW(IntPtr.Zero, ex.Message, AppInfo.Title, 0x10u); // MB_ICONERROR
            }
            catch
            {
            }

            _singleInstanceMutex?.Dispose();
            Environment.Exit(1);
        }
    }

    internal static void LogCrash(Exception? exception)
    {
        try
        {
            File.AppendAllText(
                Path.Combine(Path.GetTempPath(), "pinquick-crash.log"),
                $"[{DateTime.Now:O}] {exception}\n");
        }
        catch
        {
        }
    }

    private static bool TryAcquireSingleInstance()
    {
        _singleInstanceMutex = new Mutex(
            initiallyOwned: true,
            name: SingleInstanceMutexName,
            createdNew: out var isFirstInstance);

        if (isFirstInstance)
        {
            return true;
        }

        ActivateExistingInstance();
        Environment.Exit(0);
        return false;
    }

    private static void ActivateExistingInstance()
    {
        try
        {
            MessageBoxW(
                IntPtr.Zero,
                Loc.T("AlreadyRunningMessage"),
                Loc.T("AlreadyRunningTitle"),
                0x40u | 0x0u); // MB_ICONINFORMATION | MB_OK

            var title = $"{AppInfo.Title} {AppInfo.Version}";
            var hwnd = FindWindowW(null, title);
            if (hwnd == IntPtr.Zero)
            {
                return;
            }

            // Pencereyi bu süreçten ShowWindow ile göstermek, tepsideki gizli WinUI
            // penceresini içeriksiz bir çerçeve olarak açıyordu. Çalışan örneğe mesaj
            // gönderilir; pencereyi kendi AppWindow'u üzerinden o gösterir.
            _ = GetWindowThreadProcessId(hwnd, out var processId);
            if (processId != 0)
            {
                AllowSetForegroundWindow(processId);
            }

            PostMessageW(hwnd, NativeWindowBridge.WmShowRequest, 0, 0);
        }
        catch
        {
        }
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr FindWindowW(string? lpClassName, string? lpWindowName);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int MessageBoxW(IntPtr hWnd, string lpText, string lpCaption, uint uType);

    [DllImport("user32.dll")]
    private static extern bool PostMessageW(IntPtr hWnd, uint msg, nint wParam, nint lParam);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

    [DllImport("user32.dll")]
    private static extern bool AllowSetForegroundWindow(uint processId);

    /// <summary>
    /// Pencere durumunu kaydeder, tepsi ikonunu ve tek örnek kilidini bırakıp süreci bitirir.
    /// </summary>
    public static void Shutdown()
    {
        ReleaseSystemResources();
        Environment.Exit(0);
    }

    private static void ReleaseSystemResources()
    {
        (Window as MainWindow)?.ReleaseSystemResources();
        _singleInstanceMutex?.Dispose();
        _singleInstanceMutex = null;
    }

    public static void Restart()
    {
        // Kilit önce bırakılır; yoksa yeni süreç "zaten çalışıyor" uyarısı verip kapanabilir.
        ReleaseSystemResources();

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = Process.GetCurrentProcess().MainModule?.FileName ?? Path.Combine(AppContext.BaseDirectory, "PinQuick.App.exe"),
                UseShellExecute = true,
            });
        }
        catch
        {
        }

        Environment.Exit(0);
    }
}
