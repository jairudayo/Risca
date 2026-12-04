using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Immutable;

namespace Risca
{
    // Cores usadas pelo código. Os estilos de botões, caixinhas e menus ficam em App.axaml.
    public static class Tema
    {
        public static readonly IBrush Fundo = Cor("#0B0B0B");
        public static readonly IBrush Elevado = Cor("#181818");
        public static readonly IBrush Borda = Cor("#222222");
        public static readonly IBrush Texto = Cor("#EDEDED");
        public static readonly IBrush TextoSuave = Cor("#7C7C7C");
        public static readonly IBrush TextoApagado = Cor("#4A4A4A");

        public static readonly IBrush CorAtrasada = Cor("#FF6B5E");
        public static readonly IBrush FundoAtrasada = Cor("#2A1513");
        public static readonly IBrush CorHoje = Cor("#F2B33D");
        public static readonly IBrush FundoHoje = Cor("#2A2110");
        public static readonly IBrush FundoEtiqueta = Cor("#1E1E1E");

        public static IBrush Cor(string hex)
        {
            return new ImmutableSolidColorBrush(Color.Parse(hex));
        }

        public static T Recurso<T>(string chave) where T : class
        {
            object valor;
            Application.Current.TryGetResource(chave, Application.Current.ActualThemeVariant, out valor);
            return valor as T;
        }
    }
}
