#nullable enable

using Godot;
using System;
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

	[Export]
	public NodePath CaminhoBotaoResultado { get; set; } = "UI/ResultadoAEstrela";

	[Export]
	public NodePath CaminhoBotaoAnimarCaminho { get; set; } = "UI/AnimarAEstrela";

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
	private Button? _botaoResultado;
	private Button? _botaoAnimarCaminho;
	private DadosMapa? _mapa;
	private List<EventoMundo>? _eventos;
	private ResumoPlano? _plano;
	private int[]? _usosPlano;

	public override void _Ready()
	{
		try
		{
			_mapa = new DadosMapa(CaminhoMapa);
		}
		catch (Exception ex)
		{
			GD.PushError($"[ControladorPrincipal] Falha ao carregar o mapa: {ex.Message}");
			return;
		}

		GD.Print("[ControladorPrincipal] Mapa carregado com sucesso.");

		_eventos = BaseEventos.Eventos
			.Select(info => new EventoMundo(info, _mapa.PosicoesEventos[info.Marcador]))
			.ToList();
		GD.Print($"[ControladorPrincipal] Total de eventos carregados: {_eventos.Count}");

		if (!CaminhoVisualizador.IsEmpty && GetNodeOrNull<VisualizadorMapa>(CaminhoVisualizador) is { } visualizador)
		{
			_visualizador = visualizador;
			_visualizador.CarregarMapa(_mapa);
			GD.Print("[ControladorPrincipal] Visualizador inicializado com o mapa.");
		}
		else if (!CaminhoVisualizador.IsEmpty)
		{
			GD.PushWarning("[ControladorPrincipal] Visualizador de mapa não encontrado ou com tipo incorreto.");
		}

		if (!CaminhoInfoLabel.IsEmpty && GetNodeOrNull<Label>(CaminhoInfoLabel) is { } rotulo)
		{
			_rotuloInfo = rotulo;
			_rotuloInfo.Text = "Mapa carregado. Clique em \"Mostrar resultado\" para executar o A*.";
			GD.Print("[ControladorPrincipal] Label de informação configurada.");
		}
		else if (!CaminhoInfoLabel.IsEmpty)
		{
			GD.PushWarning("[ControladorPrincipal] Label de informações não encontrada ou com tipo incorreto.");
		}

		if (!CaminhoBotaoResultado.IsEmpty && GetNodeOrNull<Button>(CaminhoBotaoResultado) is { } botaoResultado)
		{
			_botaoResultado = botaoResultado;
			_botaoResultado.Pressed += OnBotaoResultadoPressed;
			_botaoResultado.Pressed += () => GD.Print("[ControladorPrincipal] Evento Pressed do botão Resultado disparado.");
			_botaoResultado.ButtonDown += () => GD.Print("[ControladorPrincipal] Evento ButtonDown do botão Resultado disparado.");
			_botaoResultado.ButtonUp += () => GD.Print("[ControladorPrincipal] Evento ButtonUp do botão Resultado disparado.");
			GD.Print($"[ControladorPrincipal] Botão Resultado: Disabled={_botaoResultado.Disabled}, Visible={_botaoResultado.Visible}");
			GD.Print("[ControladorPrincipal] Botão de resultado conectado.");
		}
		else if (!CaminhoBotaoResultado.IsEmpty)
		{
			GD.PushWarning("[ControladorPrincipal] Botão de resultado não encontrado ou com tipo incorreto.");
		}

		if (!CaminhoBotaoAnimarCaminho.IsEmpty && GetNodeOrNull<Button>(CaminhoBotaoAnimarCaminho) is { } botaoAnimar)
		{
			_botaoAnimarCaminho = botaoAnimar;
			_botaoAnimarCaminho.Pressed += OnBotaoAnimarCaminhoPressed;
			_botaoAnimarCaminho.Pressed += () => GD.Print("[ControladorPrincipal] Evento Pressed do botão Animar disparado.");
			_botaoAnimarCaminho.ButtonDown += () => GD.Print("[ControladorPrincipal] Evento ButtonDown do botão Animar disparado.");
			_botaoAnimarCaminho.ButtonUp += () => GD.Print("[ControladorPrincipal] Evento ButtonUp do botão Animar disparado.");
			GD.Print($"[ControladorPrincipal] Botão Animar: Disabled={_botaoAnimarCaminho.Disabled}, Visible={_botaoAnimarCaminho.Visible}");
			GD.Print("[ControladorPrincipal] Botão de animação conectado.");
		}
		else if (!CaminhoBotaoAnimarCaminho.IsEmpty)
		{
			GD.PushWarning("[ControladorPrincipal] Botão de animação da busca não encontrado ou com tipo incorreto.");
		}
	}

	private void OnBotaoResultadoPressed()
	{
		GD.Print("[ControladorPrincipal] Botão Resultado pressionado.");

		if (_visualizador is null)
		{
			GD.PushWarning("[ControladorPrincipal] Visualizador indisponível.");
			return;
		}

		if (!TentarGarantirPlano(out var plano))
		{
			GD.PushWarning("[ControladorPrincipal] Falha ao garantir plano ao mostrar resultado.");
			return;
		}

		GD.Print("[ControladorPrincipal] Plano obtido com sucesso. Mostrando resultado final.");
		_visualizador.AplicarPlano(plano);
		_visualizador.MostrarResultadoFinal();
	}

	private void OnBotaoAnimarCaminhoPressed()
	{
		GD.Print("[ControladorPrincipal] Botão Animar Caminho pressionado.");

		if (_visualizador is null)
		{
			GD.PushWarning("[ControladorPrincipal] Visualizador indisponível.");
			return;
		}

		if (!TentarGarantirPlano(out var plano))
		{
			GD.PushWarning("[ControladorPrincipal] Falha ao garantir plano ao animar caminho.");
			return;
		}

		GD.Print("[ControladorPrincipal] Plano obtido com sucesso. Iniciando busca animada.");
		_visualizador.AplicarPlano(plano);
		_visualizador.IniciarBuscaAnimada();
	}

	private bool TentarGarantirPlano(out ResumoPlano plano)
	{
		if (_plano is not null)
		{
			GD.Print("[ControladorPrincipal] Reutilizando plano existente.");
			plano = _plano;
			return true;
		}

		if (_mapa is null || _eventos is null)
		{
			GD.PushError("[ControladorPrincipal] Mapa não está carregado; impossível executar o planejamento.");
			plano = null!;
			return false;
		}

		var planejador = new PlanejadorAgente(_mapa, _runas, _eventos);
		try
		{
			GD.Print("[ControladorPrincipal] Iniciando planejamento A*.");
			_plano = planejador.ConstruirPlano();
			GD.Print("[ControladorPrincipal] Plano construído com sucesso.");
		}
		catch (Exception ex)
		{
			GD.PushError($"[ControladorPrincipal] Falha ao planejar: {ex.Message}");
			plano = null!;
			return false;
		}

		var usos = new int[_runas.Count];
		foreach (var execucao in _plano.ExecucoesEventos)
		{
			foreach (var indice in execucao.IndicesRunas)
			{
				usos[indice]++;
			}
		}

		_usosPlano = usos;
		GD.Print("[ControladorPrincipal] Plano cacheado e resumo atualizado.");
		_rotuloInfo?.SetDeferred("text", ConstruirResumo(_plano, usos));
		ImprimirResumo(_plano, usos);

		plano = _plano;
		return true;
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
		return sb.ToString();
	}
}
