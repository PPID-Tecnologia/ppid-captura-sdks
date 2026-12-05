using Ppid.Captura.Maui;

namespace Ppid.Captura.Maui.Testes;

public class TiposAceitosTestes
{
    [Fact]
    public void Repassa_todos_os_tipos_mime()
    {
        Assert.Equal(
            ["image/jpeg", "image/png", "image/webp", "application/pdf"],
            TiposAceitos.Normalizar(["image/jpeg,image/png,image/webp,application/pdf"]));
        Assert.Equal(["image/*", "application/pdf"], TiposAceitos.Normalizar(["image/*", " application/PDF ", "image/*"]));
    }

    [Fact]
    public void Ignora_extensoes_e_vazios()
    {
        Assert.Equal(["image/png"], TiposAceitos.Normalizar([".pdf", "", null, "image/png"]));
        Assert.Empty(TiposAceitos.Normalizar([""]));
        Assert.Empty(TiposAceitos.Normalizar(null));
    }
}
