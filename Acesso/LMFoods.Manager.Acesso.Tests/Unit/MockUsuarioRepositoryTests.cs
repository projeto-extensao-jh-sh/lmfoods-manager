using LMFoods.Manager.Acesso.Data.Mock;
using LMFoods.Manager.Acesso.Domain;

namespace LMFoods.Manager.Acesso.Tests.Unit;

/// <summary>
/// Testes do repositório de usuários em memória.
/// Cada teste cria um repositório novo, então um teste não atrapalha o outro.
/// </summary>
[Trait("Categoria", "Unitario")]
public sealed class MockUsuarioRepositoryTests
{
    // Momento fixo usado como "agora", para o resultado ser sempre o mesmo
    private static readonly DateTime Agora = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    // Repositório novo, com os 4 usuários de teste
    private readonly MockUsuarioRepository _repositorio = new(new RelogioFixo(Agora));

    // Avisa o teste para parar se ele for cancelado no Test Explorer
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;


    /// <summary>
    /// O login é encontrado mesmo digitado em maiúsculas, igual ao SQL Server.
    /// </summary>
    [Fact]
    public async Task ObterPorLoginAsync_LoginEmMaiusculas_AchaUsuario()
    {
        var usuario = await _repositorio.ObterPorLoginAsync("ANA", _ct);

        Assert.NotNull(usuario);
        Assert.Equal("Ana Carvalho", usuario.Nome);
    }

    /// <summary>
    /// Login que não existe devolve null.
    /// </summary>
    [Fact]
    public async Task ObterPorLoginAsync_LoginInexistente_RetornaNull()
    {
        Assert.Null(await _repositorio.ObterPorLoginAsync("ninguem", _ct));
    }

    /// <summary>
    /// Busca pelo id e devolve o usuário com a filial e o caixa preenchidos.
    /// </summary>
    [Fact]
    public async Task ObterPorIdAsync_IdExistente_AchaUsuarioComFilialECaixa()
    {
        var usuario = await _repositorio.ObterPorIdAsync(2, _ct);

        Assert.NotNull(usuario);
        Assert.Equal("joao", usuario.Login);
        Assert.Equal("Metalurgia Maccaferri", usuario.Filial.Nome);
        Assert.Equal("Caixa 01", usuario.Caixa?.Nome);
    }

    /// <summary>
    /// Id que não existe devolve null.
    /// </summary>
    [Fact]
    public async Task ObterPorIdAsync_IdInexistente_RetornaNull()
    {
        Assert.Null(await _repositorio.ObterPorIdAsync(99, _ct));
    }

    /// <summary>
    /// Depois de salvar, a próxima busca já traz as tentativas e o bloqueio novos.
    /// </summary>
    [Fact]
    public async Task SalvarTentativasAsync_GuardaTentativasEBloqueio()
    {
        // Arrange: errou o PIN 5 vezes, o que bloqueia o usuário
        var usuario = (await _repositorio.ObterPorIdAsync(1, _ct))!;
        for (var i = 0; i < 5; i++)
            usuario.RegistrarPinIncorreto(Agora, PoliticaBloqueio.Padrao);

        // Act: grava no "banco"
        await _repositorio.SalvarTentativasAsync(usuario, _ct);

        // Assert: buscando de novo, ele continua bloqueado
        var buscadoDeNovo = (await _repositorio.ObterPorIdAsync(1, _ct))!;
        Assert.True(buscadoDeNovo.EstaBloqueado(Agora));
        Assert.Equal(Agora.AddMinutes(5), buscadoDeNovo.BloqueadoAte);
    }

    /// <summary>
    /// Mudar o usuário sem chamar o SalvarTentativasAsync não muda nada, igual ao banco.
    /// </summary>
    [Fact]
    public async Task ObterPorIdAsync_MudarSemSalvar_NaoAlteraOsDados()
    {
        // Arrange + Act: errou o PIN, mas não salvou
        var usuario = (await _repositorio.ObterPorIdAsync(1, _ct))!;
        usuario.RegistrarPinIncorreto(Agora, PoliticaBloqueio.Padrao);

        // Assert: buscando de novo, continua sem nenhuma tentativa
        var buscadoDeNovo = (await _repositorio.ObterPorIdAsync(1, _ct))!;
        Assert.Equal(0, buscadoDeNovo.TentativasFalhas);
    }

    /// <summary>
    /// Salvar um usuário que não existe não dá erro e não cria ninguém, igual a um UPDATE sem linha.
    /// </summary>
    [Fact]
    public async Task SalvarTentativasAsync_UsuarioInexistente_NaoFazNada()
    {
        var usuarioQueNaoExiste = new Usuario
        {
            Id = 99,
            Login = "fantasma",
            Nome = "Fantasma",
            PinHash = "hash",
            Filial = new Filial { Id = 1, Nome = "Maderera Bozovich" },
            TentativasFalhas = 3
        };

        await _repositorio.SalvarTentativasAsync(usuarioQueNaoExiste, _ct);

        Assert.Null(await _repositorio.ObterPorIdAsync(99, _ct));
    }


    // Relógio que sempre devolve a mesma hora, para o teste não depender do dia em que roda
    private sealed class RelogioFixo(DateTime agoraUtc) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(agoraUtc);
    }
}