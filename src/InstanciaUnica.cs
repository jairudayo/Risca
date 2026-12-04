using System;
using System.IO.Pipes;
using System.Threading;
using Avalonia.Threading;

namespace Risca
{
    // Garante uma única janela do Risca aberta por usuário. Se o app for aberto
    // de novo, a segunda cópia avisa a primeira (por um canal local) e fecha.
    public static class InstanciaUnica
    {
        static Mutex trava;

        static string Usuario { get { return Environment.UserName; } }
        static string NomeCanal { get { return "Risca-" + Usuario; } }

        static string NomeTrava
        {
            get
            {
                // No Linux, uma trava "local" vale só para o terminal/sessão que abriu o app;
                // a "global" com o nome do usuário vale para todas as janelas dele.
                return OperatingSystem.IsWindows()
                    ? "Risca-instancia-unica"
                    : "Global\\Risca-instancia-unica-" + Usuario;
            }
        }

        public static bool Assumir()
        {
            try
            {
                bool primeira;
                trava = new Mutex(true, NomeTrava, out primeira);
                if (!primeira)
                {
                    trava.Dispose();
                    trava = null;
                }
                return primeira;
            }
            catch (Exception)
            {
                // Se o sistema não permitir a trava, abre normalmente.
                return true;
            }
        }

        public static void ChamarJanelaExistente()
        {
            try
            {
                using (var cliente = new NamedPipeClientStream(".", NomeCanal, PipeDirection.Out))
                {
                    cliente.Connect(1500);
                    cliente.WriteByte(1);
                    cliente.Flush();
                }
            }
            catch (Exception) { }
        }

        // Fica escutando, em segundo plano, pedidos de outra cópia do app.
        public static void AoPedirJanela(Action acao)
        {
            var escuta = new Thread(delegate ()
            {
                int falhas = 0;
                while (falhas < 5)
                {
                    try
                    {
                        using (var servidor = new NamedPipeServerStream(NomeCanal, PipeDirection.In, 1))
                        {
                            servidor.WaitForConnection();
                            servidor.ReadByte();
                        }
                        falhas = 0;
                        Dispatcher.UIThread.Post(acao);
                    }
                    catch (Exception)
                    {
                        falhas++;
                        Thread.Sleep(1000);
                    }
                }
            });
            escuta.IsBackground = true;
            escuta.Name = "Risca-instancia-unica";
            escuta.Start();
        }
    }
}
