using Lojman.Domain.Models;

namespace Lojman.Application.Abstractions;

public interface IDataStore
{
    VeriDepo Depo { get; }
    void Yukle();
    void Kaydet();
    /// <summary>Tüm iş verisini siler; politika/açık konu şablonunu boş depo olarak yazar.</summary>
    void Sifirla(bool onceYedekAl = true);
}
