using Lojman.Application.Services;
using Lojman.Desktop.Theme;
using Lojman.Domain;
using Lojman.Domain.Models;
using Lojman.Domain.Scoring;

namespace Lojman.Desktop.Ui;

public static class UiHelpers
{
    /// <summary>Listede gösterilen durum: onay / hesap / eksik bilgiden türetilir.</summary>
    public static string BasvuruGosterimDurumu(Basvuru b, UygulamaServisi app)
    {
        if (b.Durum == BasvuruDurumu.Iptal) return "İptal";
        if (b.Durum == BasvuruDurumu.Onaylandi) return "Onaylandı";

        var eksikKontrol = b.Kontroller.Count(k => k.Durum != KontrolDurumu.KontrolEdildi);
        var zorunluBos = string.IsNullOrWhiteSpace(b.M01_AdSoyad)
            || string.IsNullOrWhiteSpace(b.M02_SicilNo)
            || b.HesabaEsasTarih is null;
        if (zorunluBos || (b.Kontroller.Count > 0 && eksikKontrol > 0 && b.Durum == BasvuruDurumu.Taslak))
        {
            if (zorunluBos) return "Eksik Bilgi";
            if (eksikKontrol > 0) return "Kontrol Bekliyor";
        }

        var hesap = app.Basvurular.SonHesaplama(b.BasvuruId);
        if (hesap is not null && hesap.Durum == HesaplamaDurumu.Kesin)
            return "Hesaplandı";
        if (hesap is not null)
            return "Kontrol Bekliyor";
        return "Taslak";
    }

    public static string PuanMetni(Hesaplama? hesap)
    {
        if (hesap is null) return "—";
        if (hesap.ToplamPuan is null) return "—";
        if (hesap.Durum != HesaplamaDurumu.Kesin)
            return hesap.ToplamPuan.Value.ToString("0.##") + "*";
        return hesap.ToplamPuan.Value.ToString("0.00");
    }

    public static DateOnly? ToDateOnly(DateTimePicker dp) =>
        dp.Checked ? DateOnly.FromDateTime(dp.Value.Date) : null;

    public static void SetDate(DateTimePicker dp, DateOnly? value)
    {
        if (value is null)
        {
            dp.Checked = false;
            return;
        }
        dp.Checked = true;
        dp.Value = value.Value.ToDateTime(TimeOnly.MinValue);
    }

    public static void FillEvetHayir(ComboBox cb, bool allowEmpty = true)
    {
        cb.Items.Clear();
        if (allowEmpty) cb.Items.Add("");
        cb.Items.Add("Evet");
        cb.Items.Add("Hayır");
    }

    public static EvetHayir? GetEvetHayir(ComboBox cb) => cb.SelectedItem?.ToString() switch
    {
        "Evet" => EvetHayir.Evet,
        "Hayır" => EvetHayir.Hayir,
        _ => null
    };

    public static void SetEvetHayir(ComboBox cb, EvetHayir? v)
    {
        cb.SelectedItem = v switch
        {
            EvetHayir.Evet => "Evet",
            EvetHayir.Hayir => "Hayır",
            _ => ""
        };
    }

    public static void FillMedeniHal(ComboBox cb)
    {
        cb.Items.Clear();
        cb.Items.Add("");
        cb.Items.Add("Bekar");
        cb.Items.Add("Evli");
    }

    public static MedeniHal? GetMedeniHal(ComboBox cb) => cb.SelectedItem?.ToString() switch
    {
        "Bekar" => MedeniHal.Bekar,
        "Evli" => MedeniHal.Evli,
        _ => null
    };

    public static void SetMedeniHal(ComboBox cb, MedeniHal? v)
    {
        cb.SelectedItem = v switch
        {
            MedeniHal.Bekar => "Bekar",
            MedeniHal.Evli => "Evli",
            _ => ""
        };
    }

    public static string DurumMetni(BasvuruDurumu d) => d switch
    {
        BasvuruDurumu.Taslak => "Taslak",
        BasvuruDurumu.Onaylandi => "Onaylandı",
        BasvuruDurumu.Iptal => "İptal",
        _ => d.ToString()
    };

    public static string PolitikaDurumMetni(PolitikaDurumu d) => d switch
    {
        PolitikaDurumu.Dogrulandi => "Doğrulandı",
        PolitikaDurumu.Dogrulanmadi => "Doğrulanmadı",
        _ => d.ToString()
    };

    public static string AcikKonuDurumMetni(AcikKonuDurumu d) => d switch
    {
        AcikKonuDurumu.Acik => "Açık",
        AcikKonuDurumu.Kapandi => "Kapandı",
        _ => d.ToString()
    };

    public static string SiralamaDurumMetni(string? durum) => durum switch
    {
        "LISTE_DISI" or "ListeDisi" => "Liste dışı",
        "RESMI" or "Resmi" or "Kesin" => "Resmi",
        "HESAPLANDI" or "Hesaplandi" => "Hesaplandı",
        _ => string.IsNullOrWhiteSpace(durum) ? "—" : durum.Replace('_', ' ')
    };

    public static string PuanKalemDurumMetni(PuanKalemDurumu d) => d switch
    {
        PuanKalemDurumu.Hesaplandi => "Hesaplandı",
        PuanKalemDurumu.KontrolBekliyor => "Kontrol bekliyor",
        PuanKalemDurumu.YontemBekliyor => "Yöntem bekliyor",
        PuanKalemDurumu.Inceleme => "İnceleme",
        _ => d.ToString()
    };

    public static string KonutTurMetni(KonutTuru t) => t switch
    {
        KonutTuru.OzelTahsisli => "Özel tahsisli",
        KonutTuru.GorevTahsisli => "Görev tahsisli",
        KonutTuru.SiraTahsisli => "Sıra tahsisli",
        KonutTuru.HizmetTahsisli => "Hizmet tahsisli",
        _ => t.ToString()
    };

    public static string KonutTurKisa(KonutTuru t) => t switch
    {
        KonutTuru.OzelTahsisli => "Özel",
        KonutTuru.GorevTahsisli => "Görev",
        KonutTuru.SiraTahsisli => "Sıra",
        KonutTuru.HizmetTahsisli => "Hizmet",
        _ => t.ToString()
    };

    /// <summary>Kart ve tahsis seçiminde türleri ayırt eden renkler.</summary>
    public static (Color Bg, Color Accent, Color Fg) KonutTurRenk(KonutTuru t) => t switch
    {
        KonutTuru.GorevTahsisli => (Color.FromArgb(232, 240, 248), Color.FromArgb(30, 77, 123), Color.FromArgb(22, 58, 96)),
        KonutTuru.HizmetTahsisli => (Color.FromArgb(255, 244, 224), Color.FromArgb(166, 98, 16), Color.FromArgb(120, 68, 8)),
        KonutTuru.OzelTahsisli => (Color.FromArgb(246, 232, 240), Color.FromArgb(122, 52, 92), Color.FromArgb(92, 36, 68)),
        _ => (Color.FromArgb(228, 242, 234), Color.FromArgb(27, 107, 72), Color.FromArgb(20, 78, 52)),
    };

    public static string DaireDurumMetni(DaireDurumu d) => d switch
    {
        DaireDurumu.Bos => "Boş",
        DaireDurumu.Tahsisli => "Tahsisli",
        DaireDurumu.Bakimda => "Bakımda",
        DaireDurumu.Kapali => "Kapalı",
        _ => d.ToString()
    };

    /// <summary>Kontrol listesindeki bölüm kodlarını okunabilir Türkçe ada çevirir.</summary>
    public static string KontrolBolumMetni(string? kod) => kod switch
    {
        "KIMLIK_ILETISIM" => "1–4. Kimlik / iletişim",
        "M05" => "5. Kamu hizmet süresi",
        "M06" => "6. Önceki kamu konutu",
        "M07" => "7. Bekleme süresi",
        "M08" => "8. Medeni hal",
        "M09" => "9. Belediye / mücavir konut",
        "M10" => "10. Diğer yerlerde konut",
        "M11" => "11. Disiplin cezası",
        "M12" => "12. Mahkûmiyet",
        "M13" => "13. Eşin çalışma durumu",
        "M14" => "14. Çocuk sayısı",
        "M15" => "15. Diğer aile ferdi",
        "M16" => "16. Personel engelliliği",
        "M17" => "17. Aile engelliliği",
        "M18" => "18. Gazi / şehit yakını",
        "M19" => "19. Şehit yakınlığı türü",
        "M20" => "20. Yıllık gelir",
        "M21" => "21. Aile fertleri listesi",
        "M22" => "22. Tercihler / bodrum",
        "MAL_BILDIRIMI" => "Mal bildirimi",
        "IMZA_TASDIK" => "İmza / tasdik",
        "BEKLEME" => "Bekleme başlangıcı",
        "KATSAYI" => "Maaş katsayısı",
        _ => string.IsNullOrWhiteSpace(kod) ? "—" : kod
    };

    public static void ShowHelp(IWin32Window owner, string title, string body)
    {
        using var dlg = new Form
        {
            Text = title,
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            ClientSize = new Size(460, 280),
            Font = AppTheme.FontBody,
            BackColor = AppTheme.Content,
        };
        var tb = new TextBox
        {
            Multiline = true,
            ReadOnly = true,
            Dock = DockStyle.Fill,
            BorderStyle = BorderStyle.None,
            Text = body,
            BackColor = AppTheme.Content,
            ForeColor = AppTheme.Text,
            ScrollBars = ScrollBars.Vertical,
        };
        var ok = new Button { Text = "Tamam", DialogResult = DialogResult.OK, Dock = DockStyle.Bottom, Height = 36 };
        dlg.Controls.Add(tb);
        dlg.Controls.Add(ok);
        dlg.AcceptButton = ok;
        dlg.ShowDialog(owner);
    }

    public static int? ParseInt(string? s) =>
        int.TryParse(s?.Trim(), out var n) ? n : null;

    public static decimal? ParseDec(string? s)
    {
        if (string.IsNullOrWhiteSpace(s)) return null;
        s = s.Replace(',', '.');
        return decimal.TryParse(s, System.Globalization.NumberStyles.Any,
            System.Globalization.CultureInfo.InvariantCulture, out var d) ? d : null;
    }
}
