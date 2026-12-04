using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;

namespace Risca
{
    public class App : Application
    {
        public override void Initialize()
        {
            AvaloniaXamlLoader.Load(this);
        }

        public override void OnFrameworkInitializationCompleted()
        {
            if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            {
                var janela = new JanelaPrincipal();
                desktop.MainWindow = janela;
                InstanciaUnica.AoPedirJanela(janela.TrazerParaFrente);
            }
            base.OnFrameworkInitializationCompleted();
        }
    }
}
