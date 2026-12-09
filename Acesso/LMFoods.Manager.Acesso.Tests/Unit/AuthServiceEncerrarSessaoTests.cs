using LMFoods.Manager.Acesso.Contracts;
using static LMFoods.Manager.Acesso.Tests.Unit.CenarioAuthService;

namespace LMFoods.Manager.Acesso.Tests.Unit;

/// <summary>
/// Testes do EncerrarSessaoAsync: o botão Sair.
/// </summary>
[Trait("Categoria", "Unitario")]
public sealed class AuthServiceEncerrarSessaoTests
{
    private readonly CenarioAuthService _cenario = new();

    // Avisa o teste para parar se ele for cancelado no Test Explorer
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;


    /// <summary>
    /// Depois do Sair, a sessão fica fechada.
    /// </summary>
    [Fact]
    public async Task EncerrarSessaoAsync_DepoisDoLogin_FechaASessao()
    {
        // Arrange: entra e guarda o número da sessão
        var login = await _cenario.Auth.AutenticarAsync(new LoginRequest(IdAna, PinCerto), _ct);
        var idSessao = login.Usuario!.IdSessao;

        // Act: clica em Sair
        await _cenario.Auth.EncerrarSessaoAsync(idSessao, _ct);

        // Assert: tentar fechar de novo devolve false, então ela já estava fechada
        Assert.False(await _cenario.Sessoes.EncerrarAsync(idSessao, _ct));
    }

    /// <summary>
    /// Clicar em Sair duas vezes (ou com uma sessão que não existe) não dá erro.
    /// </summary>
    [Fact]
    public async Task EncerrarSessaoAsync_SessaoInexistente_NaoDaErro()
    {
        var excecao = await Record.ExceptionAsync(() => _cenario.Auth.EncerrarSessaoAsync(99, _ct));

        Assert.Null(excecao);
    }
}