using System;

namespace Trabalho1AStar;

public sealed class Runa
{
    public string Nome { get; }
    public double Poder { get; }
    public int UsosMaximos { get; }
    public int UsosRestantes { get; private set; }

    public Runa(string nome, double poder, int usosMaximos = 5)
    {
        Nome = nome;
        Poder = poder;
        UsosMaximos = usosMaximos;
        Resetar();
    }

    public void Resetar() => UsosRestantes = UsosMaximos;

    public void Usar()
    {
        if (UsosRestantes <= 0)
        {
            throw new InvalidOperationException($"A runa {Nome} foi destruída!");
        }
        UsosRestantes--;
    }

    public bool Ativa() => UsosRestantes > 0;

    public int UsosConsumidos => UsosMaximos - UsosRestantes;
}
