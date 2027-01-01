using System.Runtime.InteropServices;

namespace PinQuick.App.Services;

/// <summary>
/// Ana pencereye Win32 mesaj yakalama gömerek sistem tepsisi ikonu ve
/// global kısayol (Ctrl+Space) desteği sağlar.
/// Pencere gizlendiğinde mesajlar çalışmaya devam ettiği için tepsi ikonu
/// üzerinden yeniden gösterim mümkündür.
/// </summary>
internal sealed class NativeWindowBridge : IDisposable
{
    private const uint WmApp = 0x8000;
    private const uint WmHotkey = 0x0312;
    private const int WmRButtonUp = 0x0205;
    private const int WmLButtonDblClk = 0x0203;

    private const int NifMessage = 0x0001;
    private const int NifIcon = 0x0002;
    private const int NifTip = 0x0004;
    private const int NimAdd = 0x0000;
    private const int NimDelete = 0x0002;

    private const uint TpmReturnCmd = 0x0100;
    private const uint MfString = 0x0000;
    private const uint ImageIcon = 1;
    private const uint LrLoadFromFile = 0x00000010;

    private const int IdHotkey = 0x0A01;
    private const int CmdShow = 0x1001;
    private const int CmdExit = 0x1002;
    private const int IconSize = 32;
    private const uint IconSpriteIdEmpty = 0;

    private const nint HwndTopMost = -1;
    private const nint HwndNotTopMost = -2;
    private const uint SwpNoActivate = 0x0010;
    private const uint SwpNoMove = 0x0002;
    private const uint SwpNoSize = 0x0001;
    private const uint SwpShowWindow = 0x0040;

    /// <summary>
    /// Explorer yeniden başladığında tüm pencerelere yayınlanan mesaj. Gelince tepsi
    /// ikonu yeniden eklenir; aksi halde ikon kaybolur ve gizli pencereye dönülemez.
    /// </summary>
    private static readonly uint WmTaskbarCreated = RegisterWindowMessageW("TaskbarCreated");

    /// <summary>
    /// İkinci açılan örneğin, çalışan örneğe "pencereni göster" demek için gönderdiği mesaj.
    /// Gizli pencere Win32 ShowWindow ile gösterilirse WinUI içerik çizmez ve ekranda
    /// yalnız boş çerçeve kalır; bu yüzden gösterme işini çalışan örnek kendisi yapar.
    /// </summary>
    internal static readonly uint WmShowRequest = RegisterWindowMessageW("PinQuick.ShowWindow");

    private readonly nint _hwnd;
    private readonly nint _icon;
    private nint _menu;
    private bool _trayShown;
    private bool _hotkeyRegistered;
    private int _registeredModifiers;
    private int _registeredVk;
    private bool _disposed;

    private static SubclassProcDelegate? _subclassProc;

    public event Action? ToggleWindowRequested;

    public event Action? ExitRequested;

    public event Action? ShowRequested;

    public NativeWindowBridge(nint hwnd)
    {
        _hwnd = hwnd;
        _subclassProc ??= WndProc;
        SetWindowSubclass(hwnd, _subclassProc, 1, 0);
        _icon = LoadAppIcon();
    }

    /// <summary>
    /// Sistem tepsisi ikonunu (her zaman görünür) ve global kısayolu kullanıcı
    /// ayarlarına göre açıp kapatır. Tepsi ikonu uygulama çalıştığı sürece görünür;
    /// minimizeToTray yalnızca pencere kapandığında kalıcılığı yönetir.
    /// Kısayol zaten başka bir program tarafından kullanılıyorsa RegisterHotKey
    /// başarısız olur ve false döner.
    /// </summary>
    public bool ApplySettings(bool minimizeToTray, bool hotkeyEnabled, int modifiers, int vk)
    {
        if (_disposed)
        {
            return true;
        }

        if (!_trayShown)
        {
            AddTrayIcon();
            _trayShown = true;
        }

        if (!hotkeyEnabled)
        {
            if (_hotkeyRegistered)
            {
                UnregisterHotKey(_hwnd, IdHotkey);
                _hotkeyRegistered = false;
                _registeredVk = 0;
            }

            return true;
        }

        if (_hotkeyRegistered && _registeredModifiers == modifiers && _registeredVk == vk)
        {
            return true;
        }

        if (_hotkeyRegistered)
        {
            UnregisterHotKey(_hwnd, IdHotkey);
            _hotkeyRegistered = false;
        }

        if (RegisterHotKey(_hwnd, IdHotkey, (uint)(modifiers | Hotkey.ModNoRepeat), (uint)vk))
        {
            _hotkeyRegistered = true;
            _registeredModifiers = modifiers;
            _registeredVk = vk;
            return true;
        }

        _registeredVk = 0;
        return false;
    }

    /// <summary>
    /// Pencereyi diğer tüm (topmost olmayan) pencerelerin üzerine güvenilir şekilde getirir.
    /// Windows foreground kilitlenmesini aşmak için pencere kısa süre topmost yapılır, sonra
    /// normal katmana geri alınır ve öne alınır.
    /// </summary>
    internal static void BringToFront(nint hwnd)
    {
        SetWindowPos(hwnd, HwndTopMost, 0, 0, 0, 0, SwpNoActivate | SwpNoMove | SwpNoSize | SwpShowWindow);
        SetWindowPos(hwnd, HwndNotTopMost, 0, 0, 0, 0, SwpNoActivate | SwpNoMove | SwpNoSize);
        SetForegroundWindow(hwnd);
    }

    internal static bool IsForeground(nint hwnd) => GetForegroundWindow() == hwnd;

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;

        if (_trayShown)
        {
            RemoveTrayIcon();
        }

        if (_hotkeyRegistered)
        {
            UnregisterHotKey(_hwnd, IdHotkey);
            _hotkeyRegistered = false;
        }

        if (_menu != 0)
        {
            DestroyMenu(_menu);
            _menu = 0;
        }

        if (_icon != 0)
        {
            DestroyIcon(_icon);
        }

        if (_subclassProc is not null)
        {
            RemoveWindowSubclass(_hwnd, _subclassProc, 1);
        }
    }

    private void AddTrayIcon()
    {
        var data = new NotifyIconData
        {
            cbSize = Marshal.SizeOf<NotifyIconData>(),
            hWnd = _hwnd,
            uID = 1,
            uFlags = NifMessage | NifIcon | NifTip,
            uCallbackMessage = (int)WmApp,
            hIcon = _icon,
            szTip = Loc.T("TrayTooltip"),
        };
        Shell_NotifyIconW(NimAdd, ref data);
    }

    private void RemoveTrayIcon()
    {
        var data = new NotifyIconData
        {
            cbSize = Marshal.SizeOf<NotifyIconData>(),
            hWnd = _hwnd,
            uID = 1,
        };
        Shell_NotifyIconW(NimDelete, ref data);
    }

    private nint WndProc(nint hWnd, uint uMsg, nint wParam, nint lParam, nint uIdSubclass, nint dwRefData)
    {
        if (WmTaskbarCreated != 0 && uMsg == WmTaskbarCreated && _trayShown && !_disposed)
        {
            AddTrayIcon();
        }

        if (WmShowRequest != 0 && uMsg == WmShowRequest)
        {
            ShowRequested?.Invoke();
            return 0;
        }

        if (uMsg == WmHotkey && wParam == IdHotkey)
        {
            ToggleWindowRequested?.Invoke();
            return 0;
        }

        if (uMsg == WmApp)
        {
            var message = lParam.ToInt32();
            if (message == WmRButtonUp)
            {
                ShowContextMenu();
                return 0;
            }

            if (message == WmLButtonDblClk)
            {
                ShowRequested?.Invoke();
                return 0;
            }
        }

        return DefSubclassProc(hWnd, uMsg, wParam, lParam);
    }

    private void ShowContextMenu()
    {
        if (_menu != 0)
        {
            DestroyMenu(_menu);
            _menu = 0;
        }

        _menu = CreatePopupMenu();
        AppendMenuW(_menu, MfString, CmdShow, Loc.T("TrayShow"));
        AppendMenuW(_menu, MfString, CmdExit, Loc.T("TrayExit"));

        GetCursorPos(out var point);
        SetForegroundWindow(_hwnd);

        var command = TrackPopupMenu(_menu, TpmReturnCmd, point.X, point.Y, 0, _hwnd, 0);
        if (command == CmdShow)
        {
            ShowRequested?.Invoke();
        }
        else if (command == CmdExit)
        {
            ExitRequested?.Invoke();
        }
    }

    private static nint LoadAppIcon()
    {
        var iconPath = Path.Combine(AppContext.BaseDirectory, "Assets", "AppIcon.ico");
        if (File.Exists(iconPath))
        {
            var handle = LoadImageW(IntPtr.Zero, iconPath, ImageIcon, IconSize, IconSize, LrLoadFromFile);
            if (handle != 0)
            {
                return handle;
            }
        }

        return LoadIconW(IntPtr.Zero, (nint)IconSpriteIdEmpty);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativePoint
    {
        public int X;
        public int Y;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct NotifyIconData
    {
        public int cbSize;
        public nint hWnd;
        public int uID;
        public int uFlags;
        public int uCallbackMessage;
        public nint hIcon;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string szTip;
        public int dwState;
        public int dwStateMask;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
        public string szInfo;
        public uint uTimeoutOrVersion;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)]
        public string szInfoTitle;
        public int dwInfoFlags;
        public nuint guidItem;
        public nint hBalloonIcon;
    }

    private delegate nint SubclassProcDelegate(nint hWnd, uint uMsg, nint wParam, nint lParam, nint uIdSubclass, nint dwRefData);

    [DllImport("comctl32.dll", SetLastError = true)]
    private static extern bool SetWindowSubclass(nint hWnd, SubclassProcDelegate pfnSubclass, nint uIdSubclass, nint dwRefData);

    [DllImport("comctl32.dll", SetLastError = true)]
    private static extern bool RemoveWindowSubclass(nint hWnd, SubclassProcDelegate pfnSubclass, nint uIdSubclass);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern uint RegisterWindowMessageW(string lpString);

    [DllImport("comctl32.dll")]
    private static extern nint DefSubclassProc(nint hWnd, uint uMsg, nint wParam, nint lParam);

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern bool Shell_NotifyIconW(int dwMessage, ref NotifyIconData lpData);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern nint LoadImageW(nint hInst, string lpszName, uint uType, int cxDesired, int cyDesired, uint fuLoad);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern nint LoadIconW(nint hInstance, nint lpIconName);

    [DllImport("user32.dll")]
    private static extern bool DestroyIcon(nint hIcon);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(nint hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(nint hWnd, int id);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern nint CreatePopupMenu();

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool AppendMenuW(nint hMenu, uint uFlags, nint uIDNewItem, string lpNewItem);

    [DllImport("user32.dll")]
    private static extern nint TrackPopupMenu(nint hMenu, uint uFlags, int x, int y, int nReserved, nint hWnd, nint prcRect);

    [DllImport("user32.dll")]
    private static extern bool DestroyMenu(nint hMenu);

    [DllImport("user32.dll")]
    private static extern bool GetCursorPos(out NativePoint lpPoint);

    [DllImport("user32.dll")]
    private static extern nint GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(nint hWnd);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetWindowPos(nint hWnd, nint hWndInsertAfter, int x, int y, int cx, int cy, uint uFlags);
}