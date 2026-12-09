using LMFoods.Manager.Acesso.Contracts;
using static LMFoods.Manager.Acesso.Tests.Unit.CenarioAuthService;

namespace LMFoods.Manager.Acesso.Tests.Unit;

/// <summary>
/// Testes do AutenticarAsync: a tela do PIN, com as tentativas erradas e o bloqueio.
/// Usa o BCrypt de verdade, então cada PIN conferido leva cerca de 0,1 s.
/// </summary>
[Trait("Categoria", "Unitario")]
public sealed class AuthServiceAutenticarTests
{
    private readonly CenarioAuthService _cenario = new();

    // Avisa o teste para parar se ele for cancelado no Test Explorer
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;


    /// <summary>
    /// PIN certo: entra e recebe os dados do usuário e o número da sessão.
    /// </summary>
    [Fact]
    public async Task AutenticarAsync_PinCerto_EntraComOsDadosDoUsuario()
    {
        var resultado = await Autenticar(IdJoao, PinCerto);

        Assert.True(resultado.Sucesso);
        Assert.Equal("João Operador", resultado.Usuario.Nome);
        Assert.Equal("Metalurgia Maccaferri", resultado.Usuario.Filial);
        Assert.Equal("Caixa 01", resultado.Usuario.Caixa);
        Assert.Equal(1, resultado.Usuario.IdSessao); // primeira sessão aberta
    }

    /// <summary>
    /// Gerente não tem caixa: entra com o caixa vazio.
    /// </summary>
    [Fact]
    public async Task AutenticarAsync_UsuarioSemCaixa_EntraComCaixaNulo()
    {
        var resultado = await Autenticar(IdAna, PinCerto);

        Assert.True(resultado.Sucesso);
        Assert.Null(resultado.Usuario.IdCaixa);
        Assert.Null(resultado.Usuario.Caixa);
    }

    /// <summary>
    /// PIN errado: não entra, avisa quantas tentativas restam e guarda a tentativa.
    /// </summary>
    [Fact]
    public async Task AutenticarAsync_PinErrado_AvisaTentativasRestantes()
    {
        var resultado = await Autenticar(IdAna, PinErrado);

        Assert.False(resultado.Sucesso);
        Assert.Equal(MotivoFalhaLogin.PinIncorreto, resultado.Motivo);
        Assert.Equal(4, resultado.TentativasRestantes);

        // A tentativa ficou guardada no repositório
        var ana = await _cenario.Usuarios.ObterPorIdAsync(IdAna, _ct);
        Assert.Equal(1, ana!.TentativasFalhas);
    }

    /// <summary>
    /// O quinto PIN errado bloqueia o usuário por 5 minutos.
    /// </summary>
    [Fact]
    public async Task AutenticarAsync_CincoPinsErrados_BloqueiaPorCincoMinutos()
    {
        for (var i = 0; i < 4; i++)
            await Autenticar(IdAna, PinErrado);

        var resultado = await Autenticar(IdAna, PinErrado);

        Assert.Equal(MotivoFalhaLogin.UsuarioBloqueado, resultado.Motivo);
        Assert.Equal(new DateTimeOffset(Inicio.AddMinutes(5)), resultado.BloqueadoAte);
    }

    /// <summary>
    /// Bloqueado não entra nem com o PIN certo.
    /// </summary>
    [Fact]
    public async Task AutenticarAsync_UsuarioBloqueado_RecusaMesmoComPinCerto()
    {
        var resultado = await Autenticar(IdBloqueado, PinCerto);

        Assert.Equal(MotivoFalhaLogin.UsuarioBloqueado, resultado.Motivo);
    }

    /// <summary>
    /// Depois dos 5 minutos de bloqueio, o usuário consegue entrar de novo.
    /// </summary>
    [Fact]
    public async Task AutenticarAsync_DepoisDoBloqueio_EntraDeNovo()
    {
        // Arrange: bloqueia a Ana
        for (var i = 0; i < 5; i++)
            await Autenticar(IdAna, PinErrado);

        // Act: o tempo passa 6 minutos (sem esperar de verdade)
        _cenario.Relogio.Avancar(TimeSpan.FromMinutes(6));
        var resultado = await Autenticar(IdAna, PinCerto);

        // Assert
        Assert.True(resultado.Sucesso);
    }

    /// <summary>
    /// Acertar o PIN depois de alguns erros zera as tentativas.
    /// </summary>
    [Fact]
    public async Task AutenticarAsync_PinCertoDepoisDeErros_ZeraTentativas()
    {
        await Autenticar(IdAna, PinErrado);
        await Autenticar(IdAna, PinErrado);

        await Autenticar(IdAna, PinCerto);

        var ana = await _cenario.Usuarios.ObterPorIdAsync(IdAna, _ct);
        Assert.Equal(0, ana!.TentativasFalhas);
    }

    /// <summary>
    /// Usuário desativado não entra.
    /// </summary>
    [Fact]
    public async Task AutenticarAsync_UsuarioInativo_Recusa()
    {
        var resultado = await Autenticar(IdInativo, PinCerto);

        Assert.Equal(MotivoFalhaLogin.UsuarioInativo, resultado.Motivo);
    }

    /// <summary>
    /// Id que não existe (ex.: usuário apagado entre uma tela e outra) é tratado como inativo.
    /// </summary>
    [Fact]
    public async Task AutenticarAsync_UsuarioInexistente_Recusa()
    {
        var resultado = await Autenticar(99, PinCerto);

        Assert.Equal(MotivoFalhaLogin.UsuarioInativo, resultado.Motivo);
    }

    /// <summary>
    /// Se a tela mandar o pedido vazio, dá erro na hora.
    /// </summary>
    [Fact]
    public async Task AutenticarAsync_PedidoNulo_LancaExcecao()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(() => _cenario.Auth.AutenticarAsync(null!, _ct));
    }


    // Atalho: monta o pedido da tela do PIN e chama o AutenticarAsync
    private Task<ResultadoLogin> Autenticar(int idUsuario, string pin) =>
        _cenario.Auth.AutenticarAsync(new LoginRequest(idUsuario, pin), _ct);
}