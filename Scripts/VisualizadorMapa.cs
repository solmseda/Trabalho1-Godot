#nullable enable

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Trabalho1AStar;

public partial class VisualizadorMapa : Node2D
{
	[Export]
	public int TamanhoCelula { get; set; } = 4;

	[Export]
	public float DuracaoPasso { get; set; } = 0.2f;

	[Export]
	public bool AjustarAoViewport { get; set; } = true;

	[Export]
	public float MargemViewport { get; set; } = 32f;

	[Export]
	public bool PermitirExpandir { get; set; } = true;

	private static readonly Dictionary<char, Color> CoresTerreno = new()
	{
		['M'] = new Color(139f / 255f, 69f / 255f, 19f / 255f),
		['A'] = new Color(65f / 255f, 105f / 255f, 225f / 255f),
		['N'] = new Color(224f / 255f, 248f / 255f, 255f / 255f),
		['F'] = new Color(34f / 255f, 139f / 255f, 34f / 255f),
		['D'] = new Color(210f / 255f, 180f / 255f, 140f / 255f),
		['R'] = new Color(128f / 255f, 128f / 255f, 128f / 255f),
		['.'] = new Color(245f / 255f, 245f / 255f, 245f / 255f),
		['#'] = new Color(0f, 0f, 0f),
	};

	private static readonly Color CorEvento = new Color(1f, 0.84f, 0f);
	private static readonly Color CorInicio = new Color(1f, 0.87f, 0f);
	private static readonly Color CorDestino = new Color(0.86f, 0.07f, 0.23f);
	private static readonly Color CorVisitados = new Color(0.25f, 0.41f, 0.88f, 0.25f);
	private static readonly Color CorFronteira = new Color(1f, 0.84f, 0f, 0.4f);
	private static readonly Color CorCaminho = new Color(0.86f, 0.07f, 0.23f, 0.45f);
	private static readonly Color CorCaminhoCompleto = new Color(0.86f, 0.07f, 0.23f, 0.15f);
	private static readonly Color CorAgente = new Color(1f, 0.55f, 0f);

	private DadosMapa? _mapa;
	private ResumoPlano? _plano;
	private ImageTexture? _texturaMapa;
	private Vector2 _tamanhoMapa;
	private readonly List<Vector2I> _caminho = new();
	private readonly List<QuadroExploracao> _quadrosExploracao = new();
	private int _passoAtual;
	private float _acumuladorTempo;
	private int _indiceQuadroExploracao;
	private bool _executandoExploracao;
	private readonly HashSet<Vector2I> _visitadosAnimados = new();
	private readonly HashSet<Vector2I> _fronteiraAnimada = new();
	private Vector2I? _posicaoExploracaoAtual;
	private bool _ajusteInicialRealizado;

	public override void _Ready()
	{
		SetProcess(false);
		if (GetViewport() is { } viewport)
		{
			viewport.SizeChanged += OnViewportSizeChanged;
		}
	}

	public override void _ExitTree()
	{
		if (GetViewport() is { } viewport)
		{
			viewport.SizeChanged -= OnViewportSizeChanged;
		}
	}

	public void Inicializar(DadosMapa mapa, ResumoPlano plano)
	{
		_mapa = mapa;
		_plano = plano;
		_caminho.Clear();
		_caminho.AddRange(plano.CaminhoCompleto);
		_acumuladorTempo = 0f;
		_tamanhoMapa = new Vector2(mapa.Colunas * TamanhoCelula, mapa.Linhas * TamanhoCelula);

		PrepararQuadrosExploracao(plano);

		_passoAtual = _executandoExploracao ? -1 : (_caminho.Count > 0 ? 0 : -1);

		CriarTexturaBase();
		SetProcess(_executandoExploracao || _caminho.Count > 1);
		AjustarParaViewport();
		QueueRedraw();
	}

	public override void _Process(double delta)
	{
		if (_executandoExploracao)
		{
			_acumuladorTempo += (float)delta;
			if (_acumuladorTempo >= DuracaoPasso)
			{
				_acumuladorTempo = 0f;
				if (!AvancarExploracao())
				{
					_executandoExploracao = false;
					_visitadosAnimados.Clear();
					_fronteiraAnimada.Clear();
					_posicaoExploracaoAtual = null;
					_passoAtual = _caminho.Count > 0 ? 0 : -1;
				}
				QueueRedraw();
			}

			return;
		}

		if (_caminho.Count <= 1)
		{
			return;
		}

		_acumuladorTempo += (float)delta;
		if (_acumuladorTempo >= DuracaoPasso)
		{
			_acumuladorTempo = 0f;
			if (_passoAtual < _caminho.Count - 1)
			{
				_passoAtual++;
				QueueRedraw();
			}
		}
	}

	public override void _Draw()
	{
		if (_texturaMapa != null)
		{
			DrawTextureRect(_texturaMapa, new Rect2(Vector2.Zero, _tamanhoMapa), false);
		}

		if (_mapa is null || _plano is null)
		{
			return;
		}

		var visitados = _executandoExploracao ? (IEnumerable<Vector2I>)_visitadosAnimados : _plano.Visitados;
		var fronteira = _executandoExploracao ? (IEnumerable<Vector2I>)_fronteiraAnimada : _plano.Fronteira;

		DesenharPosicoes(visitados, CorVisitados);
		DesenharPosicoes(fronteira, CorFronteira);

		if (_executandoExploracao)
		{
			if (_posicaoExploracaoAtual.HasValue)
			{
				var pos = _posicaoExploracaoAtual.Value;
				var centroExploracao = new Vector2(pos.X * TamanhoCelula + TamanhoCelula / 2f, pos.Y * TamanhoCelula + TamanhoCelula / 2f);
				DrawCircle(centroExploracao, Mathf.Max(2, TamanhoCelula / 2f), CorAgente);
			}

			return;
		}

		if (_caminho.Count > 0)
		{
			DesenharCaminho(CorCaminhoCompleto, _caminho);
			if (_passoAtual >= 0)
			{
				DesenharCaminho(CorCaminho, _caminho.Take(_passoAtual + 1));
				var posAgente = _caminho[Mathf.Clamp(_passoAtual, 0, _caminho.Count - 1)];
				var centro = new Vector2(posAgente.X * TamanhoCelula + TamanhoCelula / 2f, posAgente.Y * TamanhoCelula + TamanhoCelula / 2f);
				DrawCircle(centro, Mathf.Max(2, TamanhoCelula / 2f), CorAgente);
			}
		}
	}

	private void CriarTexturaBase()
	{
		if (_mapa is null)
		{
			return;
		}

		var width = _mapa.Colunas * TamanhoCelula;
		var height = _mapa.Linhas * TamanhoCelula;
		var image = Image.CreateEmpty(width, height, false, Image.Format.Rgba8);

		for (int y = 0; y < _mapa.Linhas; y++)
		{
			for (int x = 0; x < _mapa.Colunas; x++)
			{
				var original = _mapa.GradeOriginal[y][x];
				var simboloTerreno = _mapa.GradeTerreno[y][x];
				var cor = CoresTerreno.TryGetValue(simboloTerreno, out var corTerreno) ? corTerreno : CoresTerreno['.'];

				if (DadosMapa.MarcadoresEventos.Contains(original))
				{
					cor = CorEvento;
				}
				else if (original == 'I')
				{
					cor = CorInicio;
				}
				else if (original == 'Z')
				{
					cor = CorDestino;
				}

				image.FillRect(new Rect2I(x * TamanhoCelula, y * TamanhoCelula, TamanhoCelula, TamanhoCelula), cor);
			}
		}

		image.GenerateMipmaps();
		_texturaMapa = ImageTexture.CreateFromImage(image);
	}

	private void AjustarParaViewport(bool apenasSeNecessario = false)
	{
		if (!AjustarAoViewport || _tamanhoMapa == Vector2.Zero)
		{
			return;
		}

		var viewport = GetViewport();
		if (viewport == null)
		{
			return;
		}

		var viewportRect = viewport.GetVisibleRect();
		var viewportSize = viewportRect.Size;
		var viewportOffset = viewportRect.Position;

		if (GetWindow() is Window window)
		{
			var windowSize = window.Size;
			if (windowSize.X > 0 && windowSize.Y > 0)
			{
				viewportSize = new Vector2(windowSize.X, windowSize.Y);
				viewportOffset = Vector2.Zero;
			}
		}

		var tamanhoUtil = viewportSize;

		var fatorX = tamanhoUtil.X / _tamanhoMapa.X;
		var fatorY = tamanhoUtil.Y / _tamanhoMapa.Y;

		if (fatorX < 1f || fatorY < 1f)
		{
			var margem = new Vector2(MargemViewport, MargemViewport);
			tamanhoUtil = viewportSize - margem;
			tamanhoUtil = new Vector2(Mathf.Max(tamanhoUtil.X, 1f), Mathf.Max(tamanhoUtil.Y, 1f));
			fatorX = tamanhoUtil.X / _tamanhoMapa.X;
			fatorY = tamanhoUtil.Y / _tamanhoMapa.Y;
		}

		float fator = Mathf.Min(fatorX, fatorY);

		if (!PermitirExpandir && fator > 1f)
		{
			fator = 1f;
		}

		if (!float.IsFinite(fator) || fator <= 0f)
		{
			fator = 1f;
		}

		var tamanhoAjustado = _tamanhoMapa * fator;
		var novaPosicao = viewportOffset + (viewportSize - tamanhoAjustado) * 0.5f;

		if (apenasSeNecessario && _ajusteInicialRealizado)
		{
			bool escalaIgual = Mathf.IsEqualApprox(Scale.X, fator) && Mathf.IsEqualApprox(Scale.Y, fator);
			bool posicaoIgual = Position.DistanceTo(novaPosicao) <= 0.5f;
			if (escalaIgual && posicaoIgual)
			{
				return;
			}
		}

		Scale = new Vector2(fator, fator);
		Position = novaPosicao;
		_ajusteInicialRealizado = true;
	}

	private void OnViewportSizeChanged()
	{
		AjustarParaViewport(apenasSeNecessario: true);
	}

	private void PrepararQuadrosExploracao(ResumoPlano plano)
	{
		_quadrosExploracao.Clear();
		_visitadosAnimados.Clear();
		_fronteiraAnimada.Clear();
		_posicaoExploracaoAtual = null;
		_indiceQuadroExploracao = -1;

		bool primeiroSegmento = true;
		foreach (var segmento in plano.Segmentos)
		{
			var passos = segmento.Resultado.PassosExploracao;
			if (passos.Count == 0)
			{
				continue;
			}

			if (!primeiroSegmento)
			{
				_quadrosExploracao.Add(QuadroExploracao.CriarReset());
			}

			primeiroSegmento = false;

			foreach (var passo in passos)
			{
				_quadrosExploracao.Add(new QuadroExploracao(passo.Atual, passo.Fronteira));
			}
		}

		_executandoExploracao = _quadrosExploracao.Count > 0;
	}

	private bool AvancarExploracao()
	{
		_indiceQuadroExploracao++;
		if (_indiceQuadroExploracao >= _quadrosExploracao.Count)
		{
			return false;
		}

		var quadro = _quadrosExploracao[_indiceQuadroExploracao];
		if (quadro.Reset)
		{
			_visitadosAnimados.Clear();
			_fronteiraAnimada.Clear();
			_posicaoExploracaoAtual = null;
			return true;
		}

		_visitadosAnimados.Add(quadro.Atual);
		_fronteiraAnimada.Clear();
		foreach (var pos in quadro.Fronteira)
		{
			_fronteiraAnimada.Add(pos);
		}

		_posicaoExploracaoAtual = quadro.Atual;
		return true;
	}

	private void DesenharPosicoes(IEnumerable<Vector2I> posicoes, Color cor)
	{
		foreach (var posicao in posicoes)
		{
			var rect = new Rect2(posicao.X * TamanhoCelula, posicao.Y * TamanhoCelula, TamanhoCelula, TamanhoCelula);
			DrawRect(rect, cor, filled: true);
		}
	}

	private void DesenharCaminho(Color cor, IEnumerable<Vector2I> posicoes)
	{
		foreach (var posicao in posicoes)
		{
			var rect = new Rect2(posicao.X * TamanhoCelula, posicao.Y * TamanhoCelula, TamanhoCelula, TamanhoCelula);
			DrawRect(rect, cor, filled: true);
		}
	}

	private readonly struct QuadroExploracao
	{
		public bool Reset { get; }
		public Vector2I Atual { get; }
		public IReadOnlyCollection<Vector2I> Fronteira { get; }

		public QuadroExploracao(Vector2I atual, IReadOnlyCollection<Vector2I> fronteira)
		{
			Reset = false;
			Atual = atual;
			Fronteira = fronteira;
		}

		private QuadroExploracao(bool reset)
		{
			Reset = reset;
			Atual = default;
			Fronteira = Array.Empty<Vector2I>();
		}

		public static QuadroExploracao CriarReset() => new QuadroExploracao(true);
	}
}
