using Microsoft.Maui.Controls;

#if WINDOWS
using Microsoft.UI.Xaml;
using Microsoft.UI.Windowing;
using WinRT.Interop;
using Microsoft.UI;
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
            // Garantir que a mudança para fullscreen aconteça após o handler nativo estar disponível
            window.HandlerChanged += (s, e) =>
            {
                if (window.Handler?.PlatformView is Microsoft.UI.Xaml.Window nativeWindow)
                {
                    var hwnd = WindowNative.GetWindowHandle(nativeWindow);
                    var windowId = Microsoft.UI.Win32Interop.GetWindowIdFromWindow(hwnd);
                    var appWindow = AppWindow.GetFromWindowId(windowId);

                    // Não entrar em FullScreen para preservar os botões de minimizar/fechar.
                    // Se quiser apenas maximizar a janela mantendo os botões, use Overlapped.
                    if (appWindow?.Presenter?.Kind == AppWindowPresenterKind.FullScreen)
                    {
                        appWindow.SetPresenter(AppWindowPresenterKind.Overlapped);
                    }
                }
            };
#endif

            return window;
        }

    }
}