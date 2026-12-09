using LMFoods.Manager.Acesso.Application;
using LMFoods.Manager.Acesso.Data.Mock;
using LMFoods.Manager.Acesso.Domain;
using LMFoods.Manager.Acesso.Security;

namespace LMFoods.Manager.Acesso.Tests.Unit;

/// <summary>
/// Monta o AuthService com os repositórios Mock, o BCrypt de verdade e um relógio que o teste controla.
/// Cada teste cria um cenário novo, então começa sempre com os 4 usuários de teste e sem sessões.
/// </summary>
internal sealed class CenarioAuthService
{
    // Hora em que todos os cenários começam
    public static readonly DateTime Inicio = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    // Usuários do MockDados (PIN de todos: 1234)
    public const int IdAna = 1;
    public const int IdJoao = 2;
    public const int IdInativo = 3;
    public const int IdBloqueado = 4;
    public const string PinCerto = "1234";
    public const string PinErrado = "0000";

    public RelogioDeTeste Relogio { get; } = new(Inicio);
    public MockUsuarioRepository Usuarios { get; }
    public MockSessaoUsuarioRepository Sessoes { get; }
    public AuthService Auth { get; }

    public CenarioAuthService()
    {
        Usuarios = new MockUsuarioRepository(Relogio);
        Sessoes = new MockSessaoUsuarioRepository(Relogio);
        Auth = new AuthService(Usuarios, Sessoes, new BCryptPinHasher(), PoliticaBloqueio.Padrao, Relogio);
    }
}


/// <summary>
/// Relógio que fica parado na hora que o teste quiser. O Avancar simula o tempo passando,
/// sem precisar esperar de verdade (ex.: os 5 minutos do bloqueio).
/// </summary>
internal sealed class RelogioDeTeste(DateTime inicioUtc) : TimeProvider
{
    private DateTime _agoraUtc = inicioUtc;

    public override DateTimeOffset GetUtcNow() => new(_agoraUtc);

    public void Avancar(TimeSpan tempo) => _agoraUtc += tempo;
}