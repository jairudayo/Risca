using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Controls.Documents;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Styling;
using Avalonia.Threading;

namespace Risca
{
    public class JanelaPrincipal : Window
    {
        // Desenhos dos ícones (no lugar da fonte de ícones do Windows, que não existe no Linux).
        const string IconeCalendario = "M 1.5,3.5 H 12.5 V 12.5 H 1.5 Z M 1.5,6.5 H 12.5 M 4.5,1.5 V 4.5 M 9.5,1.5 V 4.5";
        const string IconeSetaEsquerda = "M 4,0 L 0,4 L 4,8";
        const string IconeSetaDireita = "M 0,0 L 4,4 L 0,8";

        readonly IBrush corTexto = Tema.Texto;
        readonly IBrush corSuave = Tema.TextoSuave;
        readonly IBrush corApagado = Tema.TextoApagado;

        List<Tarefa> tarefas;
        string avisoAoAbrir;

        Panel camada;
        Grid conteudo;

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
        Control areaRiscadas;

        public JanelaPrincipal()
        {
            Title = "Risca";
            Width = 460;
            Height = 640;
            MinWidth = 360;
            MinHeight = 420;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Background = Tema.Fundo;
            Foreground = corTexto;
            FontSize = 14;
            try
            {
                Icon = new WindowIcon(AssetLoader.Open(new Uri("avares://Risca/recursos/icone.png")));
            }
            catch (Exception) { }

            CarregarTarefas();
            conteudo = MontarInterface();
            camada = new Panel();
            camada.Children.Add(conteudo);
            Content = camada;
            Atualizar();

            UsarBarraDeTituloEscura();

            Opened += async delegate
            {
                campoTexto.Focus();
                if (avisoAoAbrir != null)
                {
                    string aviso = avisoAoAbrir;
                    avisoAoAbrir = null;
                    await Dialogo.Avisar(camada, conteudo, aviso);
                }
            };

            // Esc fecha o calendário de prazo.
            AddHandler(KeyDownEvent, delegate (object s, KeyEventArgs e)
            {
                if (e.Key == Key.Escape && popupPrazo.IsOpen)
                {
                    popupPrazo.IsOpen = false;
                    campoTexto.Focus();
                    e.Handled = true;
                }
            }, RoutingStrategies.Tunnel);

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

        // Chamado quando alguém tenta abrir o Risca de novo: traz esta janela para a frente.
        public void TrazerParaFrente()
        {
            if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
            Show();
            Activate();
        }

        // ---------- Montagem da tela ----------

        Grid MontarInterface()
        {
            var raiz = new Grid { Margin = new Thickness(20, 18, 20, 14) };
            raiz.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            raiz.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            raiz.RowDefinitions.Add(new RowDefinition(1, GridUnitType.Star));
            raiz.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

            // Cabeçalho: nome + data de hoje
            var cabecalho = new StackPanel { Margin = new Thickness(2, 0, 0, 16) };
            cabecalho.Children.Add(new TextBlock { Text = "Risca", FontSize = 24, FontWeight = FontWeight.SemiBold, Foreground = corTexto });
            subtitulo = new TextBlock { Foreground = corSuave, FontSize = 13, Margin = new Thickness(0, 2, 0, 0) };
            cabecalho.Children.Add(subtitulo);
            raiz.Children.Add(cabecalho);

            // Barra de entrada arredondada: texto + prazo + botão
            var entrada = new Grid();
            entrada.ColumnDefinitions.Add(new ColumnDefinition(1, GridUnitType.Star));
            entrada.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
            entrada.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));

            var caixaTexto = new Grid();
            campoTexto = new TextBox
            {
                Padding = new Thickness(10, 0, 6, 0),
                VerticalContentAlignment = VerticalAlignment.Center,
                ContextMenu = MenuDoCampo()
            };
            campoTexto.Classes.Add("entrada");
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
                dicaTexto.IsVisible = string.IsNullOrEmpty(campoTexto.Text);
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
                Theme = Tema.Recurso<ControlTheme>("BotaoPrincipal"),
                IsDefault = true, // Enter adiciona a tarefa
                Margin = new Thickness(6, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Stretch
            };
            adicionar.Click += delegate { Adicionar(); };
            Grid.SetColumn(adicionar, 2);
            entrada.Children.Add(adicionar);

            barraEntrada = new Border
            {
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(4),
                Height = 46,
                Margin = new Thickness(0, 0, 0, 18),
                Child = entrada
            };
            barraEntrada.Classes.Add("barra");
            // Clicar em qualquer ponto vazio da barra leva ao campo de texto.
            barraEntrada.PointerPressed += delegate { campoTexto.Focus(); };
            Grid.SetRow(barraEntrada, 1);
            raiz.Children.Add(barraEntrada);

            popupPrazo = MontarPopupPrazo();
            raiz.Children.Add(popupPrazo);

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
                Theme = Tema.Recurso<ControlTheme>("Alternador"),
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
                IsVisible = false
            };
            alternadorRiscadas.IsCheckedChanged += delegate
            {
                areaRiscadas.IsVisible = alternadorRiscadas.IsChecked == true;
            };
            rodape.Children.Add(new Border { Height = 1, Background = Tema.Borda, Margin = new Thickness(0, 0, 0, 8) });
            rodape.Children.Add(alternadorRiscadas);
            rodape.Children.Add(areaRiscadas);
            Grid.SetRow(rodape, 3);
            raiz.Children.Add(rodape);

            return raiz;
        }

        // Menu do botão direito no campo de texto, em português.
        ContextMenu MenuDoCampo()
        {
            var menu = new ContextMenu();
            menu.Items.Add(ItemDeMenu("Recortar", delegate { campoTexto.Cut(); }));
            menu.Items.Add(ItemDeMenu("Copiar", delegate { campoTexto.Copy(); }));
            menu.Items.Add(ItemDeMenu("Colar", delegate { campoTexto.Paste(); }));
            menu.Items.Add(ItemDeMenu("Selecionar tudo", delegate { campoTexto.SelectAll(); }));
            return menu;
        }

        static MenuItem ItemDeMenu(string texto, Action acao)
        {
            var item = new MenuItem { Header = texto };
            item.Click += delegate { acao(); };
            return item;
        }

        // Ícone desenhado com traços que acompanham a cor do texto do botão.
        static Path Icone(string desenho, double margemDireita)
        {
            var icone = new Path
            {
                Data = Geometry.Parse(desenho),
                StrokeThickness = 1.3,
                StrokeLineCap = PenLineCap.Round,
                StrokeJoin = PenLineJoin.Round,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, margemDireita, 0)
            };
            icone.Bind(Shape.StrokeProperty, icone.GetObservable(TextElement.ForegroundProperty));
            return icone;
        }

        // ---------- Seletor de prazo ----------

        Button MontarBotaoPrazo()
        {
            var conteudoBotao = new StackPanel { Orientation = Orientation.Horizontal };
            conteudoBotao.Children.Add(Icone(IconeCalendario, 8));
            rotuloPrazo = new TextBlock { Text = "Prazo", VerticalAlignment = VerticalAlignment.Center };
            conteudoBotao.Children.Add(rotuloPrazo);

            var botao = new Button
            {
                Content = conteudoBotao,
                Theme = Tema.Recurso<ControlTheme>("BotaoDiscreto"),
                VerticalAlignment = VerticalAlignment.Stretch
            };
            ToolTip.SetTip(botao, "Escolher prazo (opcional)");
            botao.Click += delegate
            {
                // Evita reabrir no mesmo clique que acabou de fechar o calendário.
                if ((DateTime.Now - fechouPopupEm).TotalMilliseconds < 250) return;
                var referencia = prazoEscolhido ?? DateTime.Today;
                mesVisivel = new DateTime(referencia.Year, referencia.Month, 1);
                MontarDias();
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
            cabecalho.ColumnDefinitions.Add(new ColumnDefinition(1, GridUnitType.Star));
            cabecalho.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
            cabecalho.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
            tituloMes = new TextBlock { FontWeight = FontWeight.SemiBold, Foreground = corTexto, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4, 0, 0, 0) };
            cabecalho.Children.Add(tituloMes);
            var anterior = BotaoSeta(IconeSetaEsquerda, "Mês anterior", -1);
            Grid.SetColumn(anterior, 1);
            cabecalho.Children.Add(anterior);
            var proximo = BotaoSeta(IconeSetaDireita, "Próximo mês", 1);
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
                Background = Tema.Elevado,
                BorderBrush = Tema.Cor("#2A2A2A"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(14),
                Child = painel
            };

            var popup = new Popup
            {
                PlacementTarget = barraEntrada,
                Placement = PlacementMode.BottomEdgeAlignedRight,
                VerticalOffset = 8,
                IsLightDismissEnabled = true,
                Child = moldura
            };
            popup.Closed += delegate { fechouPopupEm = DateTime.Now; };
            return popup;
        }

        Button BotaoAtalho(string texto, Action acao)
        {
            var botao = new Button
            {
                Content = texto,
                Theme = Tema.Recurso<ControlTheme>("BotaoDiscreto"),
                Height = 30,
                FontSize = 13,
                Margin = new Thickness(0, 0, 4, 0)
            };
            botao.Click += delegate { acao(); };
            return botao;
        }

        Button BotaoSeta(string desenho, string dica, int meses)
        {
            var botao = new Button
            {
                Content = Icone(desenho, 0),
                Theme = Tema.Recurso<ControlTheme>("BotaoDiscreto"),
                Width = 30,
                Height = 30,
                Padding = new Thickness(0)
            };
            ToolTip.SetTip(botao, dica);
            botao.Click += delegate
            {
                mesVisivel = mesVisivel.AddMonths(meses);
                MontarDias();
            };
            return botao;
        }

        void MontarDias()
        {
            tituloMes.Text = Datas.MesAno(mesVisivel);

            gradeDias.Children.Clear();
            DateTime inicio = mesVisivel.AddDays(-(int)mesVisivel.DayOfWeek);
            for (int i = 0; i < 42; i++)
            {
                DateTime dia = inicio.AddDays(i);
                bool escolhido = prazoEscolhido.HasValue && prazoEscolhido.Value == dia;
                var botao = new Button
                {
                    Content = dia.Day.ToString(),
                    Theme = Tema.Recurso<ControlTheme>(escolhido ? "BotaoPrincipal" : "BotaoDiscreto"),
                    Height = 32,
                    Margin = new Thickness(1),
                    Padding = new Thickness(0),
                    FontSize = 13,
                    HorizontalAlignment = HorizontalAlignment.Stretch
                };
                if (!escolhido)
                {
                    botao.Foreground = dia.Month != mesVisivel.Month ? corApagado : corTexto;
                    if (dia == DateTime.Today) botao.BorderBrush = Tema.Cor("#5A5A5A");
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
                IBrush cor, fundo;
                DescreverPrazo(prazoEscolhido.Value, out texto, out cor, out fundo);
                rotuloPrazo.Text = texto;
                botaoPrazo.Foreground = corTexto;
            }
            else
            {
                rotuloPrazo.Text = "Prazo";
                botaoPrazo.ClearValue(ForegroundProperty);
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

            string resumo = pendentes.Count == 0 ? "tudo em dia"
                : pendentes.Count == 1 ? "1 pendente" : pendentes.Count + " pendentes";
            subtitulo.Text = Datas.Extenso(DateTime.Today) + "  ·  " + resumo;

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

        Control LinhaPendente(Tarefa t)
        {
            var texto = new TextBlock { Text = t.Texto, TextWrapping = TextWrapping.Wrap, Foreground = corTexto };
            var caixa = new CheckBox { Content = texto };

            var grade = new Grid();
            grade.ColumnDefinitions.Add(new ColumnDefinition(1, GridUnitType.Star));
            grade.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
            grade.Children.Add(caixa);

            if (t.Prazo.HasValue)
            {
                string descricao;
                IBrush cor, fundo;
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

            caixa.IsCheckedChanged += delegate
            {
                if (caixa.IsChecked != true) return;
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

            var cartao = new Border { Child = grade, ContextMenu = MenuDaTarefa(t) };
            cartao.Classes.Add("cartao");
            return cartao;
        }

        Control LinhaRiscada(Tarefa t)
        {
            var texto = new TextBlock
            {
                Text = t.Texto,
                TextWrapping = TextWrapping.Wrap,
                TextDecorations = TextDecorations.Strikethrough,
                Foreground = corSuave
            };
            var caixa = new CheckBox { Content = texto, IsChecked = true };
            ToolTip.SetTip(caixa, "Desmarque para voltar às pendentes");

            var grade = new Grid { Opacity = 0.75 };
            grade.ColumnDefinitions.Add(new ColumnDefinition(1, GridUnitType.Star));
            grade.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
            grade.Children.Add(caixa);

            var quando = new TextBlock
            {
                Text = Datas.DiaMes(t.ConcluidaEm.Value),
                Foreground = corApagado,
                FontSize = 12,
                Margin = new Thickness(12, 1, 0, 0),
                VerticalAlignment = VerticalAlignment.Top
            };
            Grid.SetColumn(quando, 1);
            grade.Children.Add(quando);

            caixa.IsCheckedChanged += delegate
            {
                if (caixa.IsChecked == true) return;
                Depois(1, delegate
                {
                    t.ConcluidaEm = null;
                    Salvar();
                    Atualizar();
                });
            };

            return new Border
            {
                Background = Brushes.Transparent,
                Padding = new Thickness(10, 6, 10, 6),
                CornerRadius = new CornerRadius(8),
                Child = grade,
                ContextMenu = MenuDaTarefa(t)
            };
        }

        ContextMenu MenuDaTarefa(Tarefa t)
        {
            var menu = new ContextMenu();
            menu.Items.Add(ItemDeMenu("Excluir tarefa", delegate { Excluir(t); }));
            return menu;
        }

        void DescreverPrazo(DateTime prazo, out string texto, out IBrush cor, out IBrush fundo)
        {
            int dias = (prazo.Date - DateTime.Today).Days;
            fundo = Tema.FundoEtiqueta;
            if (dias < 0) { texto = "Atrasada · " + Datas.Curta(prazo); cor = Tema.CorAtrasada; fundo = Tema.FundoAtrasada; }
            else if (dias == 0) { texto = "Hoje"; cor = Tema.CorHoje; fundo = Tema.FundoHoje; }
            else if (dias == 1) { texto = "Amanhã"; cor = corTexto; }
            else if (dias < 7) { texto = Datas.DiaCurto(prazo); cor = corSuave; }
            else { texto = Datas.Curta(prazo); cor = corSuave; }
        }

        // ---------- Ações ----------

        void Adicionar()
        {
            string texto = (campoTexto.Text ?? "").Trim();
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

        async void Excluir(Tarefa t)
        {
            bool confirmou = await Dialogo.Confirmar(camada, conteudo,
                "Excluir \"" + t.Texto + "\"?\nIsso não pode ser desfeito.", "Excluir");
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
                // A janela ainda não está na tela: o aviso aparece assim que ela abrir.
                avisoAoAbrir = "Não foi possível ler o arquivo de tarefas." +
                    (copia != null ? "\n\nUma cópia dele foi guardada em:\n" + copia : "");
                tarefas = new List<Tarefa>();
            }
        }

        async void Salvar()
        {
            try
            {
                Armazenamento.Salvar(tarefas);
            }
            catch (Exception ex)
            {
                await Dialogo.Avisar(camada, conteudo, "Não foi possível salvar as tarefas:\n\n" + ex.Message);
            }
        }

        // ---------- Utilidades ----------

        [DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr janela, int atributo, ref int valor, int tamanho);

        [DllImport("user32.dll")]
        static extern bool SetWindowPos(IntPtr janela, IntPtr depoisDe, int x, int y, int largura, int altura, uint opcoes);

        // No Windows, deixa a barra de título escura, combinando com o app.
        // (No Linux, quem desenha a barra é o próprio sistema, conforme o tema escolhido.)
        void UsarBarraDeTituloEscura()
        {
            if (!OperatingSystem.IsWindows()) return;
            try
            {
                var alca = TryGetPlatformHandle();
                if (alca == null) return;
                int sim = 1;
                if (DwmSetWindowAttribute(alca.Handle, 20, ref sim, sizeof(int)) != 0)
                    DwmSetWindowAttribute(alca.Handle, 19, ref sim, sizeof(int)); // versões mais antigas do Windows 10
                // Pede ao Windows para redesenhar a moldura já com a cor nova
                // (sem mover, redimensionar nem mudar a ordem da janela).
                SetWindowPos(alca.Handle, IntPtr.Zero, 0, 0, 0, 0, 0x0020 | 0x0001 | 0x0002 | 0x0004 | 0x0010);
            }
            catch (Exception) { }
        }

        static void Depois(int milissegundos, Action acao)
        {
            DispatcherTimer.RunOnce(acao, TimeSpan.FromMilliseconds(milissegundos));
        }
    }
}
