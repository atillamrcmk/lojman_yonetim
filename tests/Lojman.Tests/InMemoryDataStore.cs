using Lojman.Application.Abstractions;
using Lojman.Domain.Models;

namespace Lojman.Tests;

public sealed class InMemoryDataStore : IDataStore
{
    public VeriDepo Depo { get; private set; } = VeriDepo.BosOlustur();

    public void Yukle() { }

    public void Kaydet() { }

    public void BeginUpdate() { }

    public void EndUpdate() { }

    public void Sifirla(bool onceYedekAl = true) => Depo = VeriDepo.BosOlustur();
}
