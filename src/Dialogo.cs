using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Risca
{
    // Caixa de diálogo escura e arredondada, no lugar da caixa de mensagem padrão do Windows.
    public class Dialogo : Window
    {
        Dialogo(Window dono, string mensagem, string textoConfirmar, string textoCancelar)
        {
            // Só dá para ter "dono" se a janela principal já estiver na tela.
            if (dono != null && !dono.IsVisible) dono = null;
            Owner = dono;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ResizeMode = ResizeMode.NoResize;
            SizeToContent = SizeToContent.WidthAndHeight;
            ShowInTaskbar = false;
            WindowStartupLocation = dono != null ? WindowStartupLocation.CenterOwner : WindowStartupLocation.CenterScreen;
            FontFamily = new FontFamily("Segoe UI");
            FontSize = 14;
            Title = "Risca";

            var texto = new TextBlock
            {
                Text = mensagem,
                TextWrapping = TextWrapping.Wrap,
                MaxWidth = 300,
                Foreground = (Brush)FindResource("Texto"),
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
                var cancelar = new Button
                {
                    Content = textoCancelar,
                    Style = (Style)FindResource("BotaoDiscreto"),
                    Height = 34,
                    Padding = new Thickness(14, 0, 14, 0),
                    IsCancel = true,
                    Margin = new Thickness(0, 0, 8, 0)
                };
                cancelar.Click += delegate { DialogResult = false; };
                botoes.Children.Add(cancelar);
            }

            var confirmar = new Button
            {
                Content = textoConfirmar,
                Style = (Style)FindResource("BotaoPrincipal"),
                Height = 34,
                IsDefault = true,
                IsCancel = textoCancelar == null
            };
            confirmar.Click += delegate { DialogResult = true; };
            botoes.Children.Add(confirmar);

            var painel = new StackPanel();
            painel.Children.Add(texto);
            painel.Children.Add(botoes);

            var moldura = new Border
            {
                Background = (Brush)FindResource("Elevado"),
                BorderBrush = new SolidColorBrush(Color.FromRgb(0x2E, 0x2E, 0x2E)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(22, 20, 22, 18),
                MinWidth = 280,
                Child = painel
            };
            // Permite arrastar a caixa pelo fundo.
            moldura.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e) { if (e.ButtonState == MouseButtonState.Pressed) DragMove(); };
            Content = moldura;

            Loaded += delegate { confirmar.Focus(); };
        }

        public static bool Confirmar(Window dono, string mensagem, string textoConfirmar)
        {
            return new Dialogo(dono, mensagem, textoConfirmar, "Cancelar").ShowDialog() == true;
        }

        public static void Avisar(Window dono, string mensagem)
        {
            new Dialogo(dono, mensagem, "OK", null).ShowDialog();
        }
    }
}
