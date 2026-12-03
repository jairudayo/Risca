using System;
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Markup;

namespace Risca
{
    public static class Programa
    {
        [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr janela);
        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr janela, int comando);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr janela);

        [STAThread]
        public static void Main()
        {
            bool primeiraInstancia;
            using (var trava = new Mutex(true, "Risca-instancia-unica", out primeiraInstancia))
            {
                if (!primeiraInstancia)
                {
                    // Já está aberto: só traz a janela existente para a frente.
                    TrazerJanelaExistente();
                    return;
                }

                // Datas e textos sempre em português do Brasil.
                var cultura = new CultureInfo("pt-BR");
                Thread.CurrentThread.CurrentCulture = cultura;
                Thread.CurrentThread.CurrentUICulture = cultura;
                FrameworkElement.LanguageProperty.OverrideMetadata(
                    typeof(FrameworkElement),
                    new FrameworkPropertyMetadata(XmlLanguage.GetLanguage(cultura.IetfLanguageTag)));

                var app = new Application();
                app.Resources = CarregarTema();
                app.Run(new JanelaPrincipal());
            }
        }

        static ResourceDictionary CarregarTema()
        {
            using (var fluxo = Assembly.GetExecutingAssembly().GetManifestResourceStream("Risca.Tema.xaml"))
            {
                return (ResourceDictionary)XamlReader.Load(fluxo);
            }
        }

        static void TrazerJanelaExistente()
        {
            var atual = Process.GetCurrentProcess();
            foreach (var processo in Process.GetProcessesByName(atual.ProcessName))
            {
                if (processo.Id == atual.Id) continue;
                IntPtr janela = processo.MainWindowHandle;
                if (janela == IntPtr.Zero) continue;
                if (IsIconic(janela)) ShowWindow(janela, 9); // 9 = restaurar
                SetForegroundWindow(janela);
            }
        }
    }
}
