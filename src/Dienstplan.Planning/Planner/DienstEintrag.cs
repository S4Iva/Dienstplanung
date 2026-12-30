using Dienstplan.Domain.Enums;

namespace Dienstplan.Planning.Planner;

/// <summary>Leichtgewichtige Darstellung eines Dienstes für die Planungslogik.</summary>
public sealed record DienstEintrag(DateOnly Datum, Diensttyp Typ, int? PersonId);

public readonly record struct DienstSlot(DateOnly Datum, Diensttyp Typ)
{
    public DienstSlot Partner => new(Datum, AndererTyp(Typ));

    public static Diensttyp AndererTyp(Diensttyp typ) => typ == Diensttyp.Gyn ? Diensttyp.Geburtshilfe : Diensttyp.Gyn;
}
