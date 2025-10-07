using Godot;
using System.Collections.Generic;

namespace Trabalho1AStar;

public sealed record InfoEvento(char Marcador, string Nome, int Dificuldade, string Local);

public sealed class EventoMundo
{
    public InfoEvento Info { get; }
    public Vector2I Posicao { get; }

    public EventoMundo(InfoEvento info, Vector2I posicao)
    {
        Info = info;
        Posicao = posicao;
    }
}

public static class BaseEventos
{
    public static readonly IReadOnlyList<InfoEvento> Eventos = new List<InfoEvento>
    {
        new('1', "Despertar do Maculado", 55, "Capela da Graça, Limgrave"),
        new('2', "Margit, o Agouro Caído", 60, "Castelo Stormveil"),
        new('3', "Godrick, o Enxertado", 65, "Castelo Stormveil"),
        new('4', "Rennala, Rainha da Lua Cheia", 70, "Academia de Raya Lucaria"),
        new('5', "Contrato de Ranni", 75, "Torre de Ranni"),
        new('6', "Festival da Guerra de Radahn", 90, "Castelo Redmane"),
        new('7', "Derrota de Radahn", 95, "Deserto de Caelid"),
        new('8', "Exploração de Nokron", 120, "Subterrâneo - Nokron"),
        new('9', "Entrada em Altus Plateau", 125, "Elevador de Dectus"),
        new('0', "Morgott, Rei Agouro", 130, "Capital Real Leyndell"),
        new('B', "Volcano Manor e Rykard", 135, "Monte Gelmir"),
        new('C', "Forja dos Gigantes", 150, "Montanhas dos Gigantes"),
        new('E', "Mohg, Senhor do Sangue", 155, "Palácio de Mohgwyn"),
        new('G', "Maliketh, a Lâmina Negra", 160, "Crumbling Farum Azula"),
        new('H', "Godfrey / Hoarah Loux", 170, "Capital Ashen"),
        new('J', "Radagon e a Besta Primal", 180, "Coração da Árvore-Mundo"),
    };
}
