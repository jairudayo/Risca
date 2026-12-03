using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace Risca
{
    public class JanelaPrincipal : Window
    {
        static readonly FontFamily Icones = new FontFamily("Segoe MDL2 Assets");
        static readonly Brush CorAtrasada = Cor("#FF6B5E");
        static readonly Brush FundoAtrasada = Cor("#2A1513");
        static readonly Brush CorHoje = Cor("#F2B33D");
        static readonly Brush FundoHoje = Cor("#2A2110");
        static readonly Brush FundoEtiqueta = Cor("#1E1E1E");

        Brush corTexto, corSuave, corApagado;

        List<Tarefa> tarefas;

        TextBlock subtitulo;
        Border barraEntrada;
        TextBox campoTexto;
        TextBlock dicaTexto;

        Button botaoPrazo;
        TextBlock rotuloPrazo;
        Popup popupPrazo;
        DateTime? prazoEscolhido;
        DateTime mesVisivel;
        DateTime fechouPopupEm;
        TextBlock tituloMes;
        UniformGrid gradeDias;

        StackPanel listaPendentes;
        StackPanel listaRiscadas;
        ToggleButton alternadorRiscadas;
        FrameworkElement areaRiscadas;

        public JanelaPrincipal()
        {
            corTexto = (Brush)FindResource("Texto");
            corSuave = (Brush)FindResource("TextoSuave");
            corApagado = (Brush)FindResource("TextoApagado");

            Title = "Risca";
            Width = 460;
            Height = 640;
            MinWidth = 360;
            MinHeight = 420;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Background = (Brush)FindResource("Fundo");
            Foreground = corTexto;
            FontFamily = new FontFamily("Segoe UI");
            FontSize = 14;
            TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);

            SourceInitialized += delegate { UsarBarraDeTituloEscura(); };

            CarregarTarefas();
            Content = MontarInterface();
            Atualizar();

            Loaded += delegate { campoTexto.Focus(); };

            // Se o app ficar aberto de um dia para o outro, "Hoje"/"Amanhã" se atualizam sozinhos.
            var dia = DateTime.Today;
            var relogio = new DispatcherTimer { Interval = TimeSpan.FromMinutes(1) };
            relogio.Tick += delegate
            {
                if (DateTime.Today != dia)
                {
                    dia = DateTime.Today;
                    Atualizar();
                    AtualizarBotaoPrazo();
                }
            };
            relogio.Start();
        }

        // ---------- Montagem da tela ----------

        UIElement MontarInterface()
        {
            var raiz = new Grid { Margin = new Thickness(20, 18, 20, 14) };
            raiz.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            raiz.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            raiz.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            raiz.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            // Cabeçalho: nome + data de hoje
            var cabecalho = new StackPanel { Margin = new Thickness(2, 0, 0, 16) };
            cabecalho.Children.Add(new TextBlock { Text = "Risca", FontSize = 24, FontWeight = FontWeights.SemiBold, Foreground = corTexto });
            subtitulo = new TextBlock { Foreground = corSuave, FontSize = 13, Margin = new Thickness(0, 2, 0, 0) };
            cabecalho.Children.Add(subtitulo);
            raiz.Children.Add(cabecalho);

            // Barra de entrada arredondada: texto + prazo + botão
            var entrada = new Grid();
            entrada.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            entrada.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            entrada.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var caixaTexto = new Grid();
            campoTexto = new TextBox { Padding = new Thickness(10, 0, 6, 0), VerticalContentAlignment = VerticalAlignment.Center };
            dicaTexto = new TextBlock
            {
                Text = "Nova tarefa…",
                Foreground = corApagado,
                Margin = new Thickness(12, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center,
                IsHitTestVisible = false
            };
            campoTexto.TextChanged += delegate
            {
                dicaTexto.Visibility = campoTexto.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
            };
            caixaTexto.Children.Add(campoTexto);
            caixaTexto.Children.Add(dicaTexto);
            entrada.Children.Add(caixaTexto);

            botaoPrazo = MontarBotaoPrazo();
            Grid.SetColumn(botaoPrazo, 1);
            entrada.Children.Add(botaoPrazo);

            var adicionar = new Button
            {
                Content = "Adicionar",
                Style = (Style)FindResource("BotaoPrincipal"),
                IsDefault = true, // Enter adiciona a tarefa
                Margin = new Thickness(6, 0, 0, 0)
            };
            adicionar.Click += delegate { Adicionar(); };
            Grid.SetColumn(adicionar, 2);
            entrada.Children.Add(adicionar);

            barraEntrada = new Border
            {
                Background = (Brush)FindResource("Superficie"),
                BorderBrush = (Brush)FindResource("Borda"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(4),
                Height = 46,
                Margin = new Thickness(0, 0, 0, 18),
                Child = entrada
            };
            barraEntrada.IsKeyboardFocusWithinChanged += delegate
            {
                barraEntrada.BorderBrush = (Brush)FindResource(barraEntrada.IsKeyboardFocusWithin ? "BordaFoco" : "Borda");
            };
            // Clicar em qualquer ponto vazio da barra leva ao campo de texto.
            barraEntrada.MouseLeftButtonDown += delegate { campoTexto.Focus(); };
            Grid.SetRow(barraEntrada, 1);
            raiz.Children.Add(barraEntrada);

            popupPrazo = MontarPopupPrazo();

            // Tarefas pendentes
            listaPendentes = new StackPanel();
            var rolagem = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Content = listaPendentes,
                Focusable = false
            };
            Grid.SetRow(rolagem, 2);
            raiz.Children.Add(rolagem);

            // Seção "Riscadas", fechada por padrão
            var rodape = new StackPanel { Margin = new Thickness(0, 10, 0, 0) };
            alternadorRiscadas = new ToggleButton
            {
                Style = (Style)FindResource("Alternador"),
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(-4, 0, 0, 0)
            };
            listaRiscadas = new StackPanel { Margin = new Thickness(0, 6, 0, 0) };
            areaRiscadas = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                MaxHeight = 210,
                Content = listaRiscadas,
                Focusable = false,
                Visibility = Visibility.Collapsed
            };
            alternadorRiscadas.Checked += delegate { areaRiscadas.Visibility = Visibility.Visible; };
            alternadorRiscadas.Unchecked += delegate { areaRiscadas.Visibility = Visibility.Collapsed; };
            rodape.Children.Add(new Border { Height = 1, Background = (Brush)FindResource("Borda"), Margin = new Thickness(0, 0, 0, 8) });
            rodape.Children.Add(alternadorRiscadas);
            rodape.Children.Add(areaRiscadas);
            Grid.SetRow(rodape, 3);
            raiz.Children.Add(rodape);

            return raiz;
        }

        // ---------- Seletor de prazo ----------

        Button MontarBotaoPrazo()
        {
            var conteudo = new StackPanel { Orientation = Orientation.Horizontal };
            conteudo.Children.Add(new TextBlock
            {
                Text = "",
                FontFamily = Icones,
                FontSize = 13,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 1, 8, 0)
            });
            rotuloPrazo = new TextBlock { Text = "Prazo", VerticalAlignment = VerticalAlignment.Center };
            conteudo.Children.Add(rotuloPrazo);

            var botao = new Button
            {
                Content = conteudo,
                Style = (Style)FindResource("BotaoDiscreto"),
                ToolTip = "Escolher prazo (opcional)"
            };
            botao.Click += delegate
            {
                // Evita reabrir no mesmo clique que acabou de fechar o calendário.
                if ((DateTime.Now - fechouPopupEm).TotalMilliseconds < 250) return;
                var referencia = prazoEscolhido ?? DateTime.Today;
                mesVisivel = new DateTime(referencia.Year, referencia.Month, 1);
                MontarDias();
                popupPrazo.HorizontalOffset = barraEntrada.ActualWidth - 284;
                popupPrazo.IsOpen = true;
            };
            return botao;
        }

        Popup MontarPopupPrazo()
        {
            var painel = new StackPanel { Width = 252 };

            // Atalhos rápidos
            var atalhos = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(-4, 0, 0, 10) };
            atalhos.Children.Add(BotaoAtalho("Hoje", delegate { EscolherPrazo(DateTime.Today); }));
            atalhos.Children.Add(BotaoAtalho("Amanhã", delegate { EscolherPrazo(DateTime.Today.AddDays(1)); }));
            atalhos.Children.Add(BotaoAtalho("Sem prazo", delegate { EscolherPrazo(null); }));
            painel.Children.Add(atalhos);

            // Mês + setas
            var cabecalho = new Grid { Margin = new Thickness(0, 0, 0, 6) };
            cabecalho.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            cabecalho.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            cabecalho.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            tituloMes = new TextBlock { FontWeight = FontWeights.SemiBold, Foreground = corTexto, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4, 0, 0, 0) };
            cabecalho.Children.Add(tituloMes);
            var anterior = BotaoSeta("", "Mês anterior", -1);
            Grid.SetColumn(anterior, 1);
            cabecalho.Children.Add(anterior);
            var proximo = BotaoSeta("", "Próximo mês", 1);
            Grid.SetColumn(proximo, 2);
            cabecalho.Children.Add(proximo);
            painel.Children.Add(cabecalho);

            // Dias da semana
            var semana = new UniformGrid { Columns = 7, Margin = new Thickness(0, 0, 0, 2) };
            foreach (var letra in new[] { "D", "S", "T", "Q", "Q", "S", "S" })
            {
                semana.Children.Add(new TextBlock
                {
                    Text = letra,
                    FontSize = 11,
                    Foreground = corApagado,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 4, 0, 4)
                });
            }
            painel.Children.Add(semana);

            gradeDias = new UniformGrid { Columns = 7, Rows = 6 };
            painel.Children.Add(gradeDias);

            var moldura = new Border
            {
                Background = (Brush)FindResource("Elevado"),
                BorderBrush = Cor("#2A2A2A"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(14),
                Child = painel
            };

            var popup = new Popup
            {
                PlacementTarget = barraEntrada,
                Placement = PlacementMode.Bottom,
                VerticalOffset = 8,
                StaysOpen = false,
                AllowsTransparency = true,
                PopupAnimation = PopupAnimation.Fade,
                Child = moldura
            };
            popup.Closed += delegate { fechouPopupEm = DateTime.Now; };
            popup.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.Key == Key.Escape) { popup.IsOpen = false; campoTexto.Focus(); }
            };
            return popup;
        }

        Button BotaoAtalho(string texto, Action acao)
        {
            var botao = new Button
            {
                Content = texto,
                Style = (Style)FindResource("BotaoDiscreto"),
                Height = 30,
                FontSize = 13,
                Margin = new Thickness(0, 0, 4, 0)
            };
            botao.Click += delegate { acao(); };
            return botao;
        }

        Button BotaoSeta(string icone, string dica, int meses)
        {
            var botao = new Button
            {
                Content = new TextBlock { Text = icone, FontFamily = Icones, FontSize = 11 },
                Style = (Style)FindResource("BotaoDiscreto"),
                Width = 30,
                Height = 30,
                Padding = new Thickness(0),
                ToolTip = dica
            };
            botao.Click += delegate
            {
                mesVisivel = mesVisivel.AddMonths(meses);
                MontarDias();
            };
            return botao;
        }

        void MontarDias()
        {
            string nomeMes = mesVisivel.ToString("MMMM 'de' yyyy");
            tituloMes.Text = char.ToUpper(nomeMes[0]) + nomeMes.Substring(1);

            gradeDias.Children.Clear();
            DateTime inicio = mesVisivel.AddDays(-(int)mesVisivel.DayOfWeek);
            for (int i = 0; i < 42; i++)
            {
                DateTime dia = inicio.AddDays(i);
                bool escolhido = prazoEscolhido.HasValue && prazoEscolhido.Value == dia;
                var botao = new Button
                {
                    Content = dia.Day.ToString(),
                    Style = (Style)FindResource(escolhido ? "BotaoPrincipal" : "BotaoDiscreto"),
                    Height = 32,
                    Margin = new Thickness(1),
                    Padding = new Thickness(0),
                    FontSize = 13
                };
                if (!escolhido)
                {
                    if (dia.Month != mesVisivel.Month) botao.Foreground = corApagado;
                    else botao.Foreground = corTexto;
                    if (dia == DateTime.Today) botao.BorderBrush = Cor("#5A5A5A");
                }
                botao.Click += delegate { EscolherPrazo(dia); };
                gradeDias.Children.Add(botao);
            }
        }

        void EscolherPrazo(DateTime? dia)
        {
            prazoEscolhido = dia;
            popupPrazo.IsOpen = false;
            AtualizarBotaoPrazo();
            campoTexto.Focus();
        }

        void AtualizarBotaoPrazo()
        {
            if (prazoEscolhido.HasValue)
            {
                string texto;
                Brush cor, fundo;
                DescreverPrazo(prazoEscolhido.Value, out texto, out cor, out fundo);
                rotuloPrazo.Text = texto;
                botaoPrazo.Foreground = corTexto;
            }
            else
            {
                rotuloPrazo.Text = "Prazo";
                botaoPrazo.ClearValue(Control.ForegroundProperty);
            }
        }

        // ---------- Listas ----------

        void Atualizar()
        {
            var pendentes = tarefas
                .Where(t => !t.Concluida)
                .OrderBy(t => t.Prazo.HasValue ? 0 : 1)
                .ThenBy(t => t.Prazo)
                .ThenBy(t => t.CriadaEm)
                .ToList();

            string hoje = DateTime.Today.ToString("dddd, d 'de' MMMM");
            hoje = char.ToUpper(hoje[0]) + hoje.Substring(1);
            string resumo = pendentes.Count == 0 ? "tudo em dia"
                : pendentes.Count == 1 ? "1 pendente" : pendentes.Count + " pendentes";
            subtitulo.Text = hoje + "  ·  " + resumo;

            listaPendentes.Children.Clear();
            foreach (var t in pendentes) listaPendentes.Children.Add(LinhaPendente(t));
            if (pendentes.Count == 0)
            {
                listaPendentes.Children.Add(new TextBlock
                {
                    Text = "Nada pendente por aqui.",
                    Foreground = corApagado,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 48, 0, 0)
                });
            }

            listaRiscadas.Children.Clear();
            var riscadas = tarefas
                .Where(t => t.Concluida)
                .OrderByDescending(t => t.ConcluidaEm)
                .ToList();
            foreach (var t in riscadas) listaRiscadas.Children.Add(LinhaRiscada(t));
            if (riscadas.Count == 0)
            {
                listaRiscadas.Children.Add(new TextBlock
                {
                    Text = "Nenhuma tarefa riscada ainda.",
                    Foreground = corApagado,
                    FontSize = 13,
                    Margin = new Thickness(6, 2, 0, 6)
                });
            }

            alternadorRiscadas.Content = "Riscadas  ·  " + riscadas.Count;
        }

        UIElement LinhaPendente(Tarefa t)
        {
            var texto = new TextBlock { Text = t.Texto, TextWrapping = TextWrapping.Wrap, Foreground = corTexto };
            var caixa = new CheckBox { Content = texto, ToolTip = null };

            var grade = new Grid();
            grade.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grade.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grade.Children.Add(caixa);

            if (t.Prazo.HasValue)
            {
                string descricao;
                Brush cor, fundo;
                DescreverPrazo(t.Prazo.Value, out descricao, out cor, out fundo);
                var etiqueta = new Border
                {
                    Background = fundo,
                    CornerRadius = new CornerRadius(6),
                    Padding = new Thickness(8, 2, 8, 3),
                    Margin = new Thickness(12, 0, 0, 0),
                    VerticalAlignment = VerticalAlignment.Top,
                    Child = new TextBlock { Text = descricao, Foreground = cor, FontSize = 12 }
                };
                Grid.SetColumn(etiqueta, 1);
                grade.Children.Add(etiqueta);
            }

            caixa.Checked += delegate
            {
                // Mostra o risco por um instante antes de mover a tarefa para baixo.
                texto.TextDecorations = TextDecorations.Strikethrough;
                texto.Foreground = corSuave;
                caixa.IsHitTestVisible = false;
                Depois(350, delegate
                {
                    t.ConcluidaEm = DateTime.Now;
                    Salvar();
                    Atualizar();
                });
            };

            var cartao = new Border { Style = (Style)FindResource("Cartao"), Child = grade };
            cartao.ContextMenu = MenuDaTarefa(t);
            return cartao;
        }

        UIElement LinhaRiscada(Tarefa t)
        {
            var texto = new TextBlock
            {
                Text = t.Texto,
                TextWrapping = TextWrapping.Wrap,
                TextDecorations = TextDecorations.Strikethrough,
                Foreground = corSuave
            };
            var caixa = new CheckBox { Content = texto, IsChecked = true, ToolTip = "Desmarque para voltar às pendentes" };

            var grade = new Grid { Opacity = 0.75 };
            grade.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grade.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grade.Children.Add(caixa);

            var quando = new TextBlock
            {
                Text = t.ConcluidaEm.Value.ToString("dd/MM"),
                Foreground = corApagado,
                FontSize = 12,
                Margin = new Thickness(12, 1, 0, 0),
                VerticalAlignment = VerticalAlignment.Top
            };
            Grid.SetColumn(quando, 1);
            grade.Children.Add(quando);

            caixa.Unchecked += delegate
            {
                Depois(1, delegate
                {
                    t.ConcluidaEm = null;
                    Salvar();
                    Atualizar();
                });
            };

            var linha = new Border
            {
                Background = Brushes.Transparent,
                Padding = new Thickness(10, 6, 10, 6),
                CornerRadius = new CornerRadius(8),
                Child = grade,
                ContextMenu = MenuDaTarefa(t)
            };
            return linha;
        }

        ContextMenu MenuDaTarefa(Tarefa t)
        {
            var excluir = new MenuItem { Header = "Excluir tarefa" };
            excluir.Click += delegate { Excluir(t); };
            var menu = new ContextMenu();
            menu.Items.Add(excluir);
            return menu;
        }

        void DescreverPrazo(DateTime prazo, out string texto, out Brush cor, out Brush fundo)
        {
            int dias = (prazo.Date - DateTime.Today).Days;
            fundo = FundoEtiqueta;
            if (dias < 0) { texto = "Atrasada · " + FormatarData(prazo); cor = CorAtrasada; fundo = FundoAtrasada; }
            else if (dias == 0) { texto = "Hoje"; cor = CorHoje; fundo = FundoHoje; }
            else if (dias == 1) { texto = "Amanhã"; cor = corTexto; }
            else if (dias < 7) { texto = prazo.ToString("ddd, dd/MM"); cor = corSuave; }
            else { texto = FormatarData(prazo); cor = corSuave; }
        }

        static string FormatarData(DateTime data)
        {
            return data.Year == DateTime.Today.Year ? data.ToString("dd/MM") : data.ToString("dd/MM/yyyy");
        }

        // ---------- Ações ----------

        void Adicionar()
        {
            string texto = campoTexto.Text.Trim();
            if (texto.Length == 0)
            {
                campoTexto.Focus();
                return;
            }

            tarefas.Add(new Tarefa
            {
                Id = Guid.NewGuid().ToString("N"),
                Texto = texto,
                Prazo = prazoEscolhido,
                CriadaEm = DateTime.Now
            });
            Salvar();

            campoTexto.Clear();
            prazoEscolhido = null;
            AtualizarBotaoPrazo();
            Atualizar();
            campoTexto.Focus();
        }

        void Excluir(Tarefa t)
        {
            bool confirmou = Dialogo.Confirmar(this, "Excluir \"" + t.Texto + "\"?\nIsso não pode ser desfeito.", "Excluir");
            if (confirmou)
            {
                tarefas.Remove(t);
                Salvar();
                Atualizar();
            }
            campoTexto.Focus();
        }

        // ---------- Dados ----------

        void CarregarTarefas()
        {
            try
            {
                tarefas = Armazenamento.Carregar();
            }
            catch (Exception)
            {
                string copia = null;
                try { copia = Armazenamento.GuardarCopiaDanificada(); } catch (Exception) { }
                Dialogo.Avisar(this,
                    "Não foi possível ler o arquivo de tarefas." +
                    (copia != null ? "\n\nUma cópia dele foi guardada em:\n" + copia : ""));
                tarefas = new List<Tarefa>();
            }
        }

        void Salvar()
        {
            try
            {
                Armazenamento.Salvar(tarefas);
            }
            catch (Exception ex)
            {
                Dialogo.Avisar(this, "Não foi possível salvar as tarefas:\n\n" + ex.Message);
            }
        }

        // ---------- Utilidades ----------

        [DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr janela, int atributo, ref int valor, int tamanho);

        // Deixa a barra de título do Windows escura, combinando com o app.
        void UsarBarraDeTituloEscura()
        {
            try
            {
                IntPtr janela = new WindowInteropHelper(this).Handle;
                int sim = 1;
                if (DwmSetWindowAttribute(janela, 20, ref sim, sizeof(int)) != 0)
                    DwmSetWindowAttribute(janela, 19, ref sim, sizeof(int)); // versões mais antigas do Windows 10
            }
            catch (Exception) { }
        }

        static void Depois(int milissegundos, Action acao)
        {
            var temporizador = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(milissegundos) };
            temporizador.Tick += delegate
            {
                temporizador.Stop();
                acao();
            };
            temporizador.Start();
        }

        static Brush Cor(string hex)
        {
            var pincel = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            pincel.Freeze();
            return pincel;
        }
    }
}
