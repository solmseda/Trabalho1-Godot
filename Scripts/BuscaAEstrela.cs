#nullable enable

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Trabalho1AStar;

public sealed class ResultadoCaminho
{
    public IReadOnlyList<Vector2I> Caminho { get; }
    public double Custo { get; }
    public IReadOnlyCollection<Vector2I> Visitados { get; }
    public IReadOnlyCollection<Vector2I> Fronteira { get; }
    public IReadOnlyDictionary<Vector2I, double> Custos { get; }
    public IReadOnlyList<PassoExploracao> PassosExploracao { get; }

    public ResultadoCaminho(
        IReadOnlyList<Vector2I> caminho,
        double custo,
        IReadOnlyCollection<Vector2I> visitados,
        IReadOnlyCollection<Vector2I> fronteira,
        IReadOnlyDictionary<Vector2I, double> custos,
        IReadOnlyList<PassoExploracao> passosExploracao)
    {
        Caminho = caminho;
        Custo = custo;
        Visitados = visitados;
        Fronteira = fronteira;
        Custos = custos;
        PassosExploracao = passosExploracao;
    }
}

public sealed class PassoExploracao
{
    public Vector2I Atual { get; }
    public IReadOnlyCollection<Vector2I> Fronteira { get; }

    public PassoExploracao(Vector2I atual, IReadOnlyCollection<Vector2I> fronteira)
    {
        Atual = atual;
        Fronteira = fronteira;
    }
}

public static class BuscaAEstrela
{
    public static ResultadoCaminho? EncontrarCaminho(DadosMapa mapa, Vector2I inicio, Vector2I objetivo)
    {
        var comparer = Comparer<(double Priority, int TieBreaker)>.Create((a, b) =>
        {
            var priorityComparison = a.Priority.CompareTo(b.Priority);
            if (priorityComparison != 0)
            {
                return priorityComparison;
            }
            return a.TieBreaker.CompareTo(b.TieBreaker);
        });

        var frontierQueue = new PriorityQueue<Vector2I, (double Priority, int TieBreaker)>();
        var parents = new Dictionary<Vector2I, Vector2I?> { [inicio] = null };
        var gScores = new Dictionary<Vector2I, double> { [inicio] = 0.0 };
        var visited = new HashSet<Vector2I>();
        var passos = new List<PassoExploracao>();

        int tieBreaker = 0;
        frontierQueue.Enqueue(inicio, (Heuristica(inicio, objetivo), tieBreaker));

        while (frontierQueue.Count > 0)
        {
            var current = frontierQueue.Dequeue();
            if (visited.Contains(current))
            {
                continue;
            }

            visited.Add(current);

            if (current == objetivo)
            {
                var path = ReconstruirCaminho(parents, objetivo);
                var frontierSet = new HashSet<Vector2I>(frontierQueue.UnorderedItems.Select(item => item.Element));
                passos.Add(new PassoExploracao(current, frontierSet));
                return new ResultadoCaminho(path, gScores[objetivo], visited, frontierSet, gScores, passos);
            }

            foreach (var vizinho in mapa.ObterVizinhos(current))
            {
                if (visited.Contains(vizinho))
                {
                    continue;
                }

                var terrainCost = mapa.ObterCusto(vizinho);
                if (double.IsPositiveInfinity(terrainCost))
                {
                    continue;
                }

                var tentative = gScores[current] + terrainCost;
                if (!gScores.TryGetValue(vizinho, out var best) || tentative < best)
                {
                    gScores[vizinho] = tentative;
                    parents[vizinho] = current;
                    tieBreaker++;
                    var priority = tentative + Heuristica(vizinho, objetivo);
                    frontierQueue.Enqueue(vizinho, (priority, tieBreaker));
                }
            }

            var snapshotFronteira = frontierQueue.UnorderedItems.Select(item => item.Element).ToArray();
            passos.Add(new PassoExploracao(current, snapshotFronteira));
        }

        return null;
    }

    private static double Heuristica(Vector2I a, Vector2I b) => Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y);

    private static List<Vector2I> ReconstruirCaminho(Dictionary<Vector2I, Vector2I?> pais, Vector2I objetivo)
    {
        var path = new List<Vector2I>();
        var current = objetivo;
        while (true)
        {
            path.Add(current);
            if (!pais.TryGetValue(current, out var pai) || pai is null)
            {
                break;
            }
            current = pai.Value;
        }

        path.Reverse();
        return path;
    }
}
