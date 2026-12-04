using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;

namespace Risca
{
    // Caixa de confirmação escura e arredondada, desenhada dentro da própria janela
    // (sobre um fundo escurecido). Assim fica igual no Windows e em qualquer Linux,
    // sem depender de como cada sistema desenha janelas transparentes.
    public class Dialogo : Panel
    {
        readonly TaskCompletionSource<bool> resposta = new TaskCompletionSource<bool>();
        readonly Button confirmar;
        readonly Button cancelar;

        Dialogo(string mensagem, string textoConfirmar, string textoCancelar)
        {
            Background = new SolidColorBrush(Color.FromArgb(0x99, 0, 0, 0));

            var texto = new TextBlock
            {
                Text = mensagem,
                TextWrapping = TextWrapping.Wrap,
                MaxWidth = 300,
                Foreground = Tema.Texto,
                LineHeight = 20
            };

            var botoes = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 20, 0, 0)
            };

            if (textoCancelar != null)
            {
                cancelar = new Button
                {
                    Content = textoCancelar,
                    Theme = Tema.Recurso<ControlTheme>("BotaoDiscreto"),
                    Height = 34,
                    Padding = new Thickness(14, 0, 14, 0),
                    Margin = new Thickness(0, 0, 8, 0)
                };
                cancelar.Click += delegate { Fechar(false); };
                botoes.Children.Add(cancelar);
            }

            confirmar = new Button
            {
                Content = textoConfirmar,
                Theme = Tema.Recurso<ControlTheme>("BotaoPrincipal"),
                Height = 34
            };
            confirmar.Click += delegate { Fechar(true); };
            botoes.Children.Add(confirmar);

            var painel = new StackPanel();
            painel.Children.Add(texto);
            painel.Children.Add(botoes);

            Children.Add(new Border
            {
                Background = Tema.Elevado,
                BorderBrush = Tema.Cor("#2E2E2E"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(22, 20, 22, 18),
                MinWidth = 280,
                Margin = new Thickness(20),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Child = painel
            });

        }

        void Fechar(bool confirmou)
        {
            resposta.TrySetResult(confirmou);
        }

        // Enter confirma, Esc cancela. Nenhuma tecla passa para a janela de trás.
        void AoApertarTecla(object remetente, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                Fechar(cancelar == null);
                e.Handled = true;
            }
            else if (e.Key == Key.Enter)
            {
                // Enter com o foco em "Cancelar" cancela; em qualquer outro lugar, confirma.
                Fechar(cancelar == null || e.Source != cancelar);
                e.Handled = true;
            }
        }

        // Mostra a caixa sobre o conteúdo da janela e espera a resposta.
        static async Task<bool> Mostrar(Panel camada, Control conteudo, string mensagem, string textoConfirmar, string textoCancelar)
        {
            var dialogo = new Dialogo(mensagem, textoConfirmar, textoCancelar);
            var janela = TopLevel.GetTopLevel(camada);
            IInputElement focoAnterior = janela?.FocusManager?.GetFocusedElement();

            conteudo.IsEnabled = false;
            camada.Children.Add(dialogo);
            // As teclas são escutadas na janela inteira: valem mesmo se o foco não estiver na caixa.
            janela?.AddHandler(KeyDownEvent, dialogo.AoApertarTecla, RoutingStrategies.Tunnel);
            Dispatcher.UIThread.Post(delegate { dialogo.confirmar.Focus(NavigationMethod.Tab); }, DispatcherPriority.Loaded);

            bool resultado = await dialogo.resposta.Task;

            janela?.RemoveHandler(KeyDownEvent, dialogo.AoApertarTecla);
            camada.Children.Remove(dialogo);
            conteudo.IsEnabled = true;
            focoAnterior?.Focus();
            return resultado;
        }

        public static Task<bool> Confirmar(Panel camada, Control conteudo, string mensagem, string textoConfirmar)
        {
            return Mostrar(camada, conteudo, mensagem, textoConfirmar, "Cancelar");
        }

        public static Task Avisar(Panel camada, Control conteudo, string mensagem)
        {
            return Mostrar(camada, conteudo, mensagem, "OK", null);
        }
    }
}
