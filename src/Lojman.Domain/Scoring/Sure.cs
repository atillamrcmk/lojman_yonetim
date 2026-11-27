namespace Lojman.Domain.Scoring;

/// <summary>
/// Yıl/ay/gün süresi. Yöntemler politika onayına bağlıdır (AK-01, AK-10).
/// </summary>
public readonly record struct Sure(int Yil = 0, int Ay = 0, int Gun = 0)
{
    public override string ToString() => $"{Yil} yıl {Ay} ay {Gun} gün";

    /// <summary>Ay 30 gün, yıl 12 ay sayılarak taşır.</summary>
    public Sure Normal()
    {
        var gun = PyMod(Gun, 30);
        var ay = Ay + PyDiv(Gun, 30);
        return new Sure(Yil + PyDiv(ay, 12), PyMod(ay, 12), gun);
    }

    public static Sure operator +(Sure a, Sure b) =>
        new Sure(a.Yil + b.Yil, a.Ay + b.Ay, a.Gun + b.Gun).Normal();

    public int CompareTo(Sure other)
    {
        var c = Yil.CompareTo(other.Yil);
        if (c != 0) return c;
        c = Ay.CompareTo(other.Ay);
        if (c != 0) return c;
        return Gun.CompareTo(other.Gun);
    }

    private static int PyDiv(int a, int b) => (int)Math.Floor((double)a / b);
    private static int PyMod(int a, int b) => a - b * PyDiv(a, b);
}
