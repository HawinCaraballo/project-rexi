namespace Rexi.Domain.Common;

/// <summary>Regla común de «Deshacer»: solo quien tomó la decisión, y dentro del primer minuto (igual que comprobantes y vehículos).</summary>
public static class UndoRules
{
    public static readonly TimeSpan Window = TimeSpan.FromMinutes(1);

    public static bool Allows(string decidedBy, DateTimeOffset decidedAt, string by, DateTimeOffset now) =>
        by.Length > 0 && decidedBy == by && now - decidedAt <= Window;
}
