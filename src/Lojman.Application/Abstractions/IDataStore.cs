using Lojman.Domain.Models;

namespace Lojman.Application.Abstractions;

public interface IDataStore
{
    VeriDepo Depo { get; }
    void Yukle();
    void Kaydet();

    /// <summary>
    /// Birden fazla mutasyonu tek Excel yazımında birleştirmek için.
    /// Her BeginUpdate bir EndUpdate ile kapatılmalı; en dış EndUpdate bekleyen Kaydet'i flush eder.
    /// </summary>
    void BeginUpdate();
    void EndUpdate();

    /// <summary>Tüm iş verisini siler; politika/açık konu şablonunu boş depo olarak yazar.</summary>
    void Sifirla(bool onceYedekAl = true);
}
