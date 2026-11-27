using Lojman.Domain.Models;
using Lojman.Domain.Scoring;

namespace Lojman.Application.Abstractions;

public interface IReportService
{
    string BeyannameYaz(Basvuru basvuru, string hedefDosya);
    string PuanDokumuYaz(PuanSonucu sonuc, string hedefDosya);
    string SiraCetveliYaz(SiraCetveli cetvel, string hedefDosya);
}
