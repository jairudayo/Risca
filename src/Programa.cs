using System;
using Avalonia;
using Avalonia.Media;

namespace Risca
{
    public static class Programa
    {
        [STAThread]
        public static void Main(string[] args)
        {
            if (!InstanciaUnica.Assumir())
            {
                // Já está aberto: só traz a janela existente para a frente.
                InstanciaUnica.ChamarJanelaExistente();
                return;
            }

            MontarApp().StartWithClassicDesktopLifetime(args);
        }

        public static AppBuilder MontarApp()
        {
            // A fonte Inter vai dentro do app, para ficar igual no Windows e no Linux.
            return AppBuilder.Configure<App>()
                .UsePlatformDetect()
                .WithInterFont()
                .With(new FontManagerOptions { DefaultFamilyName = "fonts:Inter#Inter" })
                // No Linux, calendário, menus e dicas são desenhados dentro da própria janela:
                // assim os cantos arredondados ficam certos mesmo em áreas de trabalho sem
                // transparência de janelas.
                .With(new X11PlatformOptions { OverlayPopups = true })
                .LogToTrace();
        }
    }
}
