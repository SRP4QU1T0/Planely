using Microsoft.Maui.Controls;

#if WINDOWS
using Microsoft.UI.Xaml;
using Microsoft.UI.Windowing;
using WinRT.Interop;
using Microsoft.UI;
using System;
using System.Runtime.InteropServices;
#endif

namespace Planely2
{
    public partial class App : Microsoft.Maui.Controls.Application
    {
        public App()
        {
            InitializeComponent();
        }

        protected override Microsoft.Maui.Controls.Window CreateWindow(IActivationState? activationState)
        {
            var window = new Microsoft.Maui.Controls.Window(new AppShell());

#if WINDOWS
            // Garantir que a mudança para "tela cheia visual" aconteça após o handler nativo estar disponível
            window.HandlerChanged += (s, e) =>
            {
                if (window.Handler?.PlatformView is Microsoft.UI.Xaml.Window nativeWindow)
                {
                    var hwnd = WindowNative.GetWindowHandle(nativeWindow);
                    var windowId = Microsoft.UI.Win32Interop.GetWindowIdFromWindow(hwnd);
                    var appWindow = AppWindow.GetFromWindowId(windowId);

                    // Use Overlapped (janela normal) e maximize a janela nativa — mantém a barra de título e os botões
                    appWindow?.SetPresenter(AppWindowPresenterKind.Overlapped);

                    // Maximiza a janela nativa mantendo botões de minimizar/fechar visíveis
                    ShowWindow(hwnd, SW_MAXIMIZE);
                }
            };
#endif

            return window;
        }

#if WINDOWS
        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
        private const int SW_MAXIMIZE = 3;
#endif

    }
}