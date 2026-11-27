using Lojman.Domain;
using Lojman.Domain.Models;

namespace Lojman.Application.Scoring;

/// <summary>Puan hesabı için gerekli tüm girdilerin düzleştirilmiş hali.</summary>
public sealed class BasvuruHesapGirdi
{
    public Basvuru Basvuru { get; init; } = new();
    public BeklemeSureci BeklemeSureci { get; init; } = new();
    public IReadOnlyList<HizmetDonemi> HizmetDonemleri { get; init; } = Array.Empty<HizmetDonemi>();
    public IReadOnlyList<OncekiLojmanKullanimi> OncekiLojmanKullanimlari { get; init; } = Array.Empty<OncekiLojmanKullanimi>();
    public IReadOnlyList<BeklemeOlayi> BeklemeOlaylari { get; init; } = Array.Empty<BeklemeOlayi>();
    public IReadOnlyList<AileFerdi> AileFertleri { get; init; } = Array.Empty<AileFerdi>();
    public IReadOnlyList<Belge> Belgeler { get; init; } = Array.Empty<Belge>();
    public IReadOnlyList<GelirKalemi> GelirKalemleri { get; init; } = Array.Empty<GelirKalemi>();
    public IReadOnlyList<Katsayi> Katsayilar { get; init; } = Array.Empty<Katsayi>();

    /// <summary>Politika kodu → doğrulanmış yöntem (doğrulanmamışsa null).</summary>
    public IReadOnlyDictionary<string, string?> Politikalar { get; init; } =
        new Dictionary<string, string?>();

    /// <summary>Kontrol bölümü → durum.</summary>
    public IReadOnlyDictionary<string, KontrolDurumu> Kontroller { get; init; } =
        new Dictionary<string, KontrolDurumu>();
}
