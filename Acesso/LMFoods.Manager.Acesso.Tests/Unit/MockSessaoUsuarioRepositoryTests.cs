using LMFoods.Manager.Acesso.Data.Mock;

namespace LMFoods.Manager.Acesso.Tests.Unit;

/// <summary>
/// Testes do repositório de sessões (login e logout) em memória.
/// Cada teste cria um repositório novo, que começa sem nenhuma sessão.
/// </summary>
[Trait("Categoria", "Unitario")]
public sealed class MockSessaoUsuarioRepositoryTests
{
    // Repositório novo e vazio. O relógio do sistema serve, porque nenhum teste confere a hora
    private readonly MockSessaoUsuarioRepository _repositorio = new(TimeProvider.System);

    // Avisa o teste para parar se ele for cancelado no Test Explorer
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;


    /// <summary>
    /// Cada sessão aberta ganha o próximo número, igual ao IDENTITY do banco.
    /// </summary>
    [Fact]
    public async Task AbrirAsync_VariasSessoes_NumerosEmSequencia()
    {
        var primeira = await _repositorio.AbrirAsync(usuarioId: 1, caixaId: null, _ct);
        var segunda = await _repositorio.AbrirAsync(usuarioId: 2, caixaId: 3, _ct);
        var terceira = await _repositorio.AbrirAsync(usuarioId: 1, caixaId: null, _ct);

        Assert.Equal(1, primeira);
        Assert.Equal(2, segunda);
        Assert.Equal(3, terceira);
    }

    /// <summary>
    /// Encerrar uma sessão que está aberta dá certo.
    /// </summary>
    [Fact]
    public async Task EncerrarAsync_SessaoAberta_RetornaTrue()
    {
        var idSessao = await _repositorio.AbrirAsync(usuarioId: 1, caixaId: null, _ct);

        Assert.True(await _repositorio.EncerrarAsync(idSessao, _ct));
    }

    /// <summary>
    /// Encerrar a mesma sessão duas vezes: a segunda devolve false (ex.: clique duplo no Sair).
    /// </summary>
    [Fact]
    public async Task EncerrarAsync_SessaoJaEncerrada_RetornaFalse()
    {
        var idSessao = await _repositorio.AbrirAsync(usuarioId: 1, caixaId: null, _ct);
        await _repositorio.EncerrarAsync(idSessao, _ct);

        Assert.False(await _repositorio.EncerrarAsync(idSessao, _ct));
    }

    /// <summary>
    /// Encerrar um número de sessão que nunca foi aberto devolve false.
    /// </summary>
    [Fact]
    public async Task EncerrarAsync_SessaoInexistente_RetornaFalse()
    {
        Assert.False(await _repositorio.EncerrarAsync(99, _ct));
    }

    /// <summary>
    /// Encerrar uma sessão não fecha as outras.
    /// </summary>
    [Fact]
    public async Task EncerrarAsync_UmaSessao_NaoMexeNasOutras()
    {
        var sessaoAna = await _repositorio.AbrirAsync(usuarioId: 1, caixaId: null, _ct);
        var sessaoJoao = await _repositorio.AbrirAsync(usuarioId: 2, caixaId: 3, _ct);

        await _repositorio.EncerrarAsync(sessaoAna, _ct);

        // A do João continua aberta, então ainda dá para encerrar
        Assert.True(await _repositorio.EncerrarAsync(sessaoJoao, _ct));
    }
}