#nullable enable

using Godot;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Trabalho1AStar;

public partial class ControladorPrincipal : Node
{
    [Export]
    public string CaminhoMapa { get; set; } = "res://Assets/mapa_t1_instancia.txt";

    [Export]
    public NodePath CaminhoVisualizador { get; set; } = "VisualizadorMapa";

    [Export]
    public NodePath CaminhoInfoLabel { get; set; } = "UI/RotuloInfo";

    private readonly List<Runa> _runas = new()
    {
        new Runa("Runa Maior de Godrick", 1.6),
        new Runa("Runa Maior de Radahn", 1.4),
        new Runa("Runa Maior de Morgott", 1.3),
        new Runa("Runa Maior de Malenia", 1.2),
        new Runa("Runa Maior de Rykard", 1.0),
    };

    private VisualizadorMapa? _visualizador;
    private Label? _rotuloInfo;

    public override void _Ready()
    {
        var mapa = new DadosMapa(CaminhoMapa);
        var eventosMundo = BaseEventos.Eventos
            .Select(info => new EventoMundo(info, mapa.PosicoesEventos[info.Marcador]))
            .ToList();

        var planejador = new PlanejadorAgente(mapa, _runas, eventosMundo);
        ResumoPlano plano;
        try
        {
            plano = planejador.ConstruirPlano();
        }
        catch (System.Exception ex)
        {
            GD.PushError($"Falha ao planejar: {ex.Message}");
            return;
        }

        if (!CaminhoVisualizador.IsEmpty && GetNodeOrNull(CaminhoVisualizador) is VisualizadorMapa visualizador)
        {
            _visualizador = visualizador;
            _visualizador.Inicializar(mapa, plano);
        }
        else if (!CaminhoVisualizador.IsEmpty)
        {
            GD.PushWarning("Visualizador de mapa não encontrado ou com tipo incorreto.");
        }

        var usos = new int[_runas.Count];
        foreach (var execucao in plano.ExecucoesEventos)
        {
            foreach (var indice in execucao.IndicesRunas)
            {
                usos[indice]++;
            }
        }

        if (!CaminhoInfoLabel.IsEmpty && GetNodeOrNull(CaminhoInfoLabel) is Label rotulo)
        {
            _rotuloInfo = rotulo;
            _rotuloInfo.Text = ConstruirResumo(plano, usos);
        }
        else if (!CaminhoInfoLabel.IsEmpty)
        {
            GD.PushWarning("Label de informações não encontrada ou com tipo incorreto.");
        }

        ImprimirResumo(plano, usos);
    }

    private void ImprimirResumo(ResumoPlano plano, IReadOnlyList<int> usos)
    {
        GD.Print("==== Resumo do Plano Encontrado ====");
        GD.Print($"Custo deslocamento: {plano.CustoTrajeto:F2}");
        GD.Print($"Custo eventos: {plano.CustoEventos:F2}");
        GD.Print($"Custo total: {plano.CustoTotal:F2}");
        GD.Print("\nOrdem dos eventos e runas utilizadas:");

        foreach (var execucao in plano.ExecucoesEventos)
        {
            var runas = execucao.IndicesRunas.Select(idx => _runas[idx].Nome);
            GD.Print($" - {execucao.Evento.Info.Marcador} | {execucao.Evento.Info.Nome}: runas [{string.Join(", ", runas)}] -> tempo {execucao.Duracao:F2}");
        }

        GD.Print("\nUso das runas:");
        for (int i = 0; i < _runas.Count; i++)
        {
            GD.Print($" - {_runas[i].Nome}: usados {usos[i]} / {_runas[i].UsosMaximos}");
        }

        GD.Print("\nTotal de passos no caminho: " + plano.CaminhoCompleto.Count);
    }

    private string ConstruirResumo(ResumoPlano plano, IReadOnlyList<int> usos)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Trabalho 1 – Busca A*");
        sb.AppendLine($"Custo total: {plano.CustoTotal:F2} (rota: {plano.CustoTrajeto:F2}, eventos: {plano.CustoEventos:F2})");
        sb.AppendLine($"Passos no caminho: {plano.CaminhoCompleto.Count}");
        sb.AppendLine();
        sb.AppendLine("Uso das runas:");
        for (int i = 0; i < _runas.Count; i++)
        {
            sb.AppendLine($"- {_runas[i].Nome}: {usos[i]} / {_runas[i].UsosMaximos}");
        }

        sb.AppendLine();
        sb.AppendLine("Próximos eventos:");
        foreach (var execucao in plano.ExecucoesEventos.Take(5))
        {
            var runas = string.Join(", ", execucao.IndicesRunas.Select(idx => _runas[idx].Nome));
            sb.AppendLine($"- {execucao.Evento.Info.Marcador}: {execucao.Duracao:F1} min [{runas}]");
        }

        if (plano.ExecucoesEventos.Count > 5)
        {
            sb.AppendLine("...");
        }

        sb.AppendLine();
        sb.AppendLine("Mapa: azul = visitados, dourado = fronteira, vermelho = caminho, círculo laranja = agente.");
        sb.AppendLine("Pressione Play para reiniciar a animação.");
        return sb.ToString();
    }
}
