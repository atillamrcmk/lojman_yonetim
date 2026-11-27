namespace Lojman.Application.Services;

public sealed class IslemHatasi : Exception
{
    public IslemHatasi(string mesaj) : base(mesaj) { }
}
