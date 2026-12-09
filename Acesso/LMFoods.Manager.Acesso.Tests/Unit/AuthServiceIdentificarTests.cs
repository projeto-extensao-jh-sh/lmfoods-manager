using static LMFoods.Manager.Acesso.Tests.Unit.CenarioAuthService;

namespace LMFoods.Manager.Acesso.Tests.Unit;

/// <summary>
/// Testes do IdentificarAsync: a primeira tela do login, onde o usuário digita o login.
/// </summary>
[Trait("Categoria", "Unitario")]
public sealed class AuthServiceIdentificarTests
{
    private readonly CenarioAuthService _cenario = new();

    // Avisa o teste para parar se ele for cancelado no Test Explorer
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;


    /// <summary>
    /// Login certo devolve o id, o nome e o cargo para a tela do PIN.
    /// </summary>
    [Fact]
    public async Task IdentificarAsync_LoginExistente_DevolveNomeECargo()
    {
        var usuario = await _cenario.Auth.IdentificarAsync("ana", _ct);

        Assert.NotNull(usuario);
        Assert.Equal(IdAna, usuario.Id);
        Assert.Equal("Ana Carvalho", usuario.Nome);
        Assert.Equal("Gerente Geral", usuario.Cargo);
    }

    /// <summary>
    /// Espaços antes e depois do login são ignorados (o AuthService faz Trim).
    /// </summary>
    [Fact]
    public async Task IdentificarAsync_LoginComEspacos_AchaUsuario()
    {
        var usuario = await _cenario.Auth.IdentificarAsync("  joao  ", _ct);

        Assert.NotNull(usuario);
        Assert.Equal(IdJoao, usuario.Id);
    }

    /// <summary>
    /// Login vazio nem chega a procurar: devolve null.
    /// </summary>
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task IdentificarAsync_LoginVazio_RetornaNull(string login)
    {
        Assert.Null(await _cenario.Auth.IdentificarAsync(login, _ct));
    }

    /// <summary>
    /// Login que não existe devolve null.
    /// </summary>
    [Fact]
    public async Task IdentificarAsync_LoginInexistente_RetornaNull()
    {
        Assert.Null(await _cenario.Auth.IdentificarAsync("ninguem", _ct));
    }

    /// <summary>
    /// Usuário desativado também devolve null, igual ao login que não existe,
    /// para a tela não mostrar se o login existe ou não.
    /// </summary>
    [Fact]
    public async Task IdentificarAsync_UsuarioInativo_RetornaNull()
    {
        Assert.Null(await _cenario.Auth.IdentificarAsync("inativo", _ct));
    }

    /// <summary>
    /// Usuário bloqueado é identificado normalmente: quem avisa do bloqueio é a tela do PIN.
    /// </summary>
    [Fact]
    public async Task IdentificarAsync_UsuarioBloqueado_DevolveUsuario()
    {
        var usuario = await _cenario.Auth.IdentificarAsync("bloqueado", _ct);

        Assert.NotNull(usuario);
        Assert.Equal(IdBloqueado, usuario.Id);
    }
}