namespace Dienstplan.Domain.Enums;

public enum AbwesenheitsTyp
{
    Urlaub = 0,
    Ausfall = 1,
    FreiWunsch = 2,
    Dienstwunsch = 3,
    Elternzeit = 5,

    /// <summary>Freizeitausgleich.</summary>
    FZA = 6,
    Fortbildung = 7,
}
