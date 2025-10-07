using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Trabalho1AStar;

public sealed class SegmentoCaminho
{
    public Vector2I Origem { get; }
    public Vector2I Destino { get; }
    public ResultadoCaminho Resultado { get; }

    public SegmentoCaminho(Vector2I origem, Vector2I destino, ResultadoCaminho resultado)
    {
        Origem = origem;
        Destino = destino;
        Resultado = resultado;
    }
}

public sealed class ExecucaoEventoPlanejada
{
    public EventoMundo Evento { get; }
    public IReadOnlyList<int> IndicesRunas { get; }
    public double Duracao { get; }

    public ExecucaoEventoPlanejada(EventoMundo evento, IReadOnlyList<int> indicesRunas, double duracao)
    {
        Evento = evento;
        IndicesRunas = indicesRunas;
        Duracao = duracao;
    }
}

public sealed class ResumoPlano
{
    public IReadOnlyList<EventoMundo> OrdemEventos { get; }
    public IReadOnlyList<SegmentoCaminho> Segmentos { get; }
    public IReadOnlyList<Vector2I> CaminhoCompleto { get; }
    public IReadOnlyList<double> CustosCumulativos { get; }
    public double CustoTrajeto { get; }
    public double CustoEventos { get; }
    public double CustoTotal { get; }
    public IReadOnlyList<ExecucaoEventoPlanejada> ExecucoesEventos { get; }
    public IReadOnlyCollection<Vector2I> Visitados { get; }
    public IReadOnlyCollection<Vector2I> Fronteira { get; }

    public ResumoPlano(
        IReadOnlyList<EventoMundo> ordemEventos,
        IReadOnlyList<SegmentoCaminho> segmentos,
        IReadOnlyList<Vector2I> caminhoCompleto,
        IReadOnlyList<double> custosCumulativos,
        double custoTrajeto,
        double custoEventos,
        IReadOnlyList<ExecucaoEventoPlanejada> execucoesEventos,
        IReadOnlyCollection<Vector2I> visitados,
        IReadOnlyCollection<Vector2I> fronteira)
    {
        OrdemEventos = ordemEventos;
        Segmentos = segmentos;
        CaminhoCompleto = caminhoCompleto;
        CustosCumulativos = custosCumulativos;
        CustoTrajeto = custoTrajeto;
        CustoEventos = custoEventos;
        CustoTotal = custoTrajeto + custoEventos;
        ExecucoesEventos = execucoesEventos;
        Visitados = visitados;
        Fronteira = fronteira;
    }
}

public sealed class PlanejadorAgente
{
    private readonly DadosMapa _mapa;
    private readonly List<Runa> _runas;
    private readonly List<EventoMundo> _eventos;
    private readonly Dictionary<(Vector2I Origem, Vector2I Destino), ResultadoCaminho> _cacheCaminhos = new();

    public PlanejadorAgente(DadosMapa mapa, IEnumerable<Runa> runas, IEnumerable<EventoMundo> eventos)
    {
        _mapa = mapa;
        _runas = runas.Select(r => new Runa(r.Nome, r.Poder, r.UsosMaximos)).ToList();
        _eventos = eventos.ToList();
    }

    public ResumoPlano ConstruirPlano()
    {
        foreach (var runa in _runas)
        {
            runa.Resetar();
        }

        var ordemEventos = ResolverOrdemEventos();
        var (execucoes, custoEventos) = PlanejarRunas(ordemEventos);
        var (segmentos, caminhoCompleto, custosCumulativos, custoTrajeto, visitados, fronteira) = MontarSegmentos(ordemEventos);

        foreach (var execucao in execucoes)
        {
            foreach (var indice in execucao.IndicesRunas)
            {
                _runas[indice].Usar();
            }
        }

        if (_runas.All(r => r.UsosRestantes <= 0))
        {
            throw new InvalidOperationException("Plano inválido: nenhuma runa permaneceu intacta.");
        }

        return new ResumoPlano(
            ordemEventos,
            segmentos,
            caminhoCompleto,
            custosCumulativos,
            custoTrajeto,
            custoEventos,
            execucoes,
            visitados,
            fronteira
        );
    }

    private List<EventoMundo> ResolverOrdemEventos()
    {
        int quantidade = _eventos.Count;
        if (quantidade == 0)
        {
            return new List<EventoMundo>();
        }

        var inicio = _mapa.Inicio;
        var destino = _mapa.Destino;

        var custoInicio = Enumerable.Range(0, quantidade)
            .Select(i => ObterCaminho(inicio, _eventos[i].Posicao).Custo)
            .ToArray();

        var custoDestino = Enumerable.Range(0, quantidade)
            .Select(i => ObterCaminho(_eventos[i].Posicao, destino).Custo)
            .ToArray();

        var custoEntre = new double[quantidade, quantidade];
        for (int i = 0; i < quantidade; i++)
        {
            for (int j = 0; j < quantidade; j++)
            {
                custoEntre[i, j] = i == j
                    ? 0
                    : ObterCaminho(_eventos[i].Posicao, _eventos[j].Posicao).Custo;
            }
        }

        int totalEstados = 1 << quantidade;
        var dp = new double[totalEstados, quantidade];
        var anterior = new (int Mascara, int Ultimo)?[totalEstados, quantidade];

        for (int mascara = 0; mascara < totalEstados; mascara++)
        {
            for (int j = 0; j < quantidade; j++)
            {
                dp[mascara, j] = double.PositiveInfinity;
            }
        }

        for (int i = 0; i < quantidade; i++)
        {
            int mascara = 1 << i;
            dp[mascara, i] = custoInicio[i];
        }

        for (int mascara = 0; mascara < totalEstados; mascara++)
        {
            for (int ultimo = 0; ultimo < quantidade; ultimo++)
            {
                if ((mascara & (1 << ultimo)) == 0)
                {
                    continue;
                }

                double custoAtual = dp[mascara, ultimo];
                if (double.IsPositiveInfinity(custoAtual))
                {
                    continue;
                }

                for (int proximo = 0; proximo < quantidade; proximo++)
                {
                    if ((mascara & (1 << proximo)) != 0)
                    {
                        continue;
                    }

                    int novaMascara = mascara | (1 << proximo);
                    double candidato = custoAtual + custoEntre[ultimo, proximo];
                    if (candidato < dp[novaMascara, proximo])
                    {
                        dp[novaMascara, proximo] = candidato;
                        anterior[novaMascara, proximo] = (mascara, ultimo);
                    }
                }
            }
        }

        int mascaraFinal = totalEstados - 1;
        double melhor = double.PositiveInfinity;
        int indiceMelhor = -1;

        for (int ultimo = 0; ultimo < quantidade; ultimo++)
        {
            double candidato = dp[mascaraFinal, ultimo] + custoDestino[ultimo];
            if (candidato < melhor)
            {
                melhor = candidato;
                indiceMelhor = ultimo;
            }
        }

        if (indiceMelhor == -1)
        {
            throw new InvalidOperationException("Não foi possível determinar uma ordem para os eventos.");
        }

        var indices = new List<int>();
        int mascaraAtual = mascaraFinal;
        int ultimoIndice = indiceMelhor;

        while (true)
        {
            indices.Add(ultimoIndice);
            var entrada = anterior[mascaraAtual, ultimoIndice];
            if (entrada is null)
            {
                break;
            }

            mascaraAtual = entrada.Value.Mascara;
            ultimoIndice = entrada.Value.Ultimo;
        }

        indices.Reverse();
        return indices.Select(i => _eventos[i]).ToList();
    }

    private (List<ExecucaoEventoPlanejada> Execucoes, double Custo) PlanejarRunas(IReadOnlyList<EventoMundo> ordemEventos)
    {
        int quantidadeRunas = _runas.Count;
        var usosIniciais = _runas.Select(r => r.UsosMaximos).ToArray();
        var memoria = new Dictionary<(int Evento, string Chave), (double Custo, int Mascara)>();

        double Resolver(int indiceEvento, int[] usos)
        {
            if (indiceEvento == ordemEventos.Count)
            {
                return usos.Any(u => u > 0) ? 0.0 : double.PositiveInfinity;
            }

            var chave = (indiceEvento, string.Join("-", usos));
            if (memoria.TryGetValue(chave, out var cache))
            {
                return cache.Custo;
            }

            double melhor = double.PositiveInfinity;
            int melhorMascara = 0;

            for (int mascara = 1; mascara < (1 << quantidadeRunas); mascara++)
            {
                double poderTotal = 0.0;
                bool valido = true;
                var proximosUsos = new int[quantidadeRunas];
                Array.Copy(usos, proximosUsos, quantidadeRunas);

                for (int i = 0; i < quantidadeRunas; i++)
                {
                    if ((mascara & (1 << i)) != 0)
                    {
                        if (proximosUsos[i] <= 0)
                        {
                            valido = false;
                            break;
                        }

                        proximosUsos[i]--;
                        poderTotal += _runas[i].Poder;
                    }
                }

                if (!valido || poderTotal <= 0.0)
                {
                    continue;
                }

                double duracao = ordemEventos[indiceEvento].Info.Dificuldade / poderTotal;
                double restante = Resolver(indiceEvento + 1, proximosUsos);
                if (double.IsPositiveInfinity(restante))
                {
                    continue;
                }

                double custoTotal = duracao + restante;
                if (custoTotal < melhor)
                {
                    melhor = custoTotal;
                    melhorMascara = mascara;
                }
            }

            memoria[chave] = (melhor, melhorMascara);
            return melhor;
        }

        double custoOtimo = Resolver(0, usosIniciais);
        if (double.IsPositiveInfinity(custoOtimo))
        {
            throw new InvalidOperationException("Não foi possível alocar as runas respeitando as restrições.");
        }

        var execucoes = new List<ExecucaoEventoPlanejada>();
        var usosAtuais = usosIniciais.ToArray();

        for (int indice = 0; indice < ordemEventos.Count; indice++)
        {
            var chave = (indice, string.Join("-", usosAtuais));
            var decisao = memoria[chave];
            int mascara = decisao.Mascara;
            var selecionadas = new List<int>();
            double poder = 0.0;

            for (int i = 0; i < quantidadeRunas; i++)
            {
                if ((mascara & (1 << i)) != 0)
                {
                    selecionadas.Add(i);
                    usosAtuais[i]--;
                    poder += _runas[i].Poder;
                }
            }

            double duracao = ordemEventos[indice].Info.Dificuldade / poder;
            execucoes.Add(new ExecucaoEventoPlanejada(ordemEventos[indice], selecionadas, duracao));
        }

        return (execucoes, custoOtimo);
    }

    private (List<SegmentoCaminho> Segmentos, List<Vector2I> Caminho, List<double> Custos, double CustoTrajeto, HashSet<Vector2I> Visitados, HashSet<Vector2I> Fronteira)
        MontarSegmentos(IReadOnlyList<EventoMundo> ordemEventos)
    {
        var segmentos = new List<SegmentoCaminho>();
        var visitadosTotal = new HashSet<Vector2I>();
        var fronteiraTotal = new HashSet<Vector2I>();
        var caminhoCompleto = new List<Vector2I>();
        double custoTrajeto = 0.0;

        var pontos = new List<Vector2I> { _mapa.Inicio };
        pontos.AddRange(ordemEventos.Select(e => e.Posicao));
        pontos.Add(_mapa.Destino);

        for (int i = 0; i < pontos.Count - 1; i++)
        {
            var origem = pontos[i];
            var destino = pontos[i + 1];
            var resultado = ObterCaminho(origem, destino);
            segmentos.Add(new SegmentoCaminho(origem, destino, resultado));
            custoTrajeto += resultado.Custo;
            visitadosTotal.UnionWith(resultado.Visitados);
            fronteiraTotal.UnionWith(resultado.Fronteira);

            for (int passo = 0; passo < resultado.Caminho.Count; passo++)
            {
                if (caminhoCompleto.Count > 0 && passo == 0)
                {
                    continue;
                }
                caminhoCompleto.Add(resultado.Caminho[passo]);
            }
        }

        var custos = new List<double>();
        double acumulado = 0.0;
        if (caminhoCompleto.Count > 0)
        {
            custos.Add(0.0);
            for (int i = 1; i < caminhoCompleto.Count; i++)
            {
                acumulado += _mapa.ObterCusto(caminhoCompleto[i]);
                custos.Add(acumulado);
            }
        }

        return (segmentos, caminhoCompleto, custos, custoTrajeto, visitadosTotal, fronteiraTotal);
    }

    private ResultadoCaminho ObterCaminho(Vector2I origem, Vector2I destino)
    {
        if (_cacheCaminhos.TryGetValue((origem, destino), out var cache))
        {
            return cache;
        }

        var resultado = BuscaAEstrela.EncontrarCaminho(_mapa, origem, destino)
            ?? throw new InvalidOperationException($"Não há caminho entre {origem} e {destino}.");

        _cacheCaminhos[(origem, destino)] = resultado;
        return resultado;
    }
}
