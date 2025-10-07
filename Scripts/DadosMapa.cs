using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Trabalho1AStar;

public sealed class DadosMapa
{
    public static readonly IReadOnlyList<char> MarcadoresEventos = new List<char>
    {
        '1', '2', '3', '4', '5', '6', '7', '8', '9', '0', 'B', 'C', 'E', 'G', 'H', 'J'
    };

    private static readonly Dictionary<char, InfoTerreno> TabelaTerreno = new()
    {
        ['M'] = new InfoTerreno('M', 50, "Montanha"),
        ['A'] = new InfoTerreno('A', 20, "Água"),
        ['N'] = new InfoTerreno('N', 15, "Neve"),
        ['F'] = new InfoTerreno('F', 10, "Floresta"),
        ['D'] = new InfoTerreno('D', 8, "Deserto"),
        ['R'] = new InfoTerreno('R', 5, "Rochoso"),
        ['.'] = new InfoTerreno('.', 1, "Terreno livre"),
        ['#'] = new InfoTerreno('#', double.PositiveInfinity, "Blocado"),
    };

    private static readonly Dictionary<char, char> AliasesTerreno = new()
    {
        ['L'] = 'M',
        ['f'] = 'F',
        ['I'] = '.',
        ['Z'] = '.',
    };

    public Vector2I Inicio { get; }
    public Vector2I Destino { get; }
    public Dictionary<char, Vector2I> PosicoesEventos { get; } = new();
    public char[][] GradeOriginal { get; }
    public char[][] GradeTerreno { get; }

    public int Linhas => GradeOriginal.Length;
    public int Colunas => GradeOriginal.Length == 0 ? 0 : GradeOriginal[0].Length;

    public DadosMapa(string caminhoRecurso)
    {
        var linhasOriginais = new List<char[]>();
        var linhasTerreno = new List<char[]>();

        using var arquivo = Godot.FileAccess.Open(caminhoRecurso, Godot.FileAccess.ModeFlags.Read);
        if (arquivo == null)
        {
            throw new FileNotFoundException($"Não foi possível abrir o arquivo: {caminhoRecurso}");
        }

        int indiceLinha = 0;
        Vector2I? inicioEncontrado = null;
        Vector2I? destinoEncontrado = null;

        while (!arquivo.EofReached())
        {
            var linha = arquivo.GetLine();
            if (string.IsNullOrEmpty(linha))
            {
                continue;
            }

            var linhaOriginal = linha.ToCharArray();
            var linhaTerreno = new char[linhaOriginal.Length];

            for (int coluna = 0; coluna < linhaOriginal.Length; coluna++)
            {
                char simbolo = linhaOriginal[coluna];
                char simboloTerreno;

                if (MarcadoresEventos.Contains(simbolo))
                {
                    PosicoesEventos[simbolo] = new Vector2I(coluna, indiceLinha);
                    simboloTerreno = '.';
                }
                else if (simbolo == 'I')
                {
                    inicioEncontrado = new Vector2I(coluna, indiceLinha);
                    simboloTerreno = '.';
                }
                else if (simbolo == 'Z')
                {
                    destinoEncontrado = new Vector2I(coluna, indiceLinha);
                    simboloTerreno = '.';
                }
                else
                {
                    simboloTerreno = AliasesTerreno.TryGetValue(simbolo, out var alias)
                        ? alias
                        : simbolo;
                }

                if (!TabelaTerreno.ContainsKey(simboloTerreno))
                {
                    simboloTerreno = '.';
                }

                linhaTerreno[coluna] = simboloTerreno;
            }

            linhasOriginais.Add(linhaOriginal);
            linhasTerreno.Add(linhaTerreno);
            indiceLinha++;
        }

        GradeOriginal = linhasOriginais.ToArray();
        GradeTerreno = linhasTerreno.ToArray();

        Inicio = inicioEncontrado ?? throw new InvalidOperationException("Símbolo 'I' não encontrado no mapa.");
        Destino = destinoEncontrado ?? throw new InvalidOperationException("Símbolo 'Z' não encontrado no mapa.");

        var faltantes = MarcadoresEventos.Where(m => !PosicoesEventos.ContainsKey(m)).ToArray();
        if (faltantes.Length > 0)
        {
            throw new InvalidOperationException($"Eventos ausentes no mapa: {string.Join(", ", faltantes)}");
        }
    }

    public double ObterCusto(Vector2I posicao)
    {
        if (!EstaDentro(posicao))
        {
            return double.PositiveInfinity;
        }

        var simbolo = GradeTerreno[posicao.Y][posicao.X];
        simbolo = AliasesTerreno.TryGetValue(simbolo, out var alias) ? alias : simbolo;

        return TabelaTerreno.TryGetValue(simbolo, out var info) ? info.Custo : TabelaTerreno['.'].Custo;
    }

    public bool EhTransponivel(Vector2I posicao) => ObterCusto(posicao) < double.PositiveInfinity;

    public bool EstaDentro(Vector2I posicao) => posicao.X >= 0 && posicao.Y >= 0 && posicao.X < Colunas && posicao.Y < Linhas;

    public IEnumerable<Vector2I> ObterVizinhos(Vector2I posicao)
    {
        var deslocamentos = new[] { Vector2I.Up, Vector2I.Down, Vector2I.Left, Vector2I.Right };
        foreach (var deslocamento in deslocamentos)
        {
            var candidato = posicao + deslocamento;
            if (EstaDentro(candidato) && EhTransponivel(candidato))
            {
                yield return candidato;
            }
        }
    }

    private readonly record struct InfoTerreno(char Simbolo, double Custo, string Descricao);
}
