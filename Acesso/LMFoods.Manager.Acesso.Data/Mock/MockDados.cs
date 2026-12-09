using LMFoods.Manager.Acesso.Domain;

namespace LMFoods.Manager.Acesso.Data.Mock;

/// <summary>
/// Dados de teste em memória, iguais aos do Seeds/001_DadosTeste.sql.
/// Usados quando o Provedor do appsettings.json é "Mock" (sem banco de dados).
/// </summary>
internal static class MockDados
{
    // Hash do PIN 1234. É o mesmo do Seeds/001_DadosTeste.sql: se mudar lá, mude aqui.
    public const string HashPin1234 = "$2a$11$lygi.wgZKCkygMiwyM1KXO/WjMwphJgBsqnyAN9Gy7oIFPFXgIrCO";

    /// <summary>As mesmas 4 filiais do seed.</summary>
    public static List<Filial> CriarFiliais() =>
    [
        new() { Id = 1, Nome = "Maderera Bozovich" },
        new() { Id = 2, Nome = "Metalurgia Maccaferri" },
        new() { Id = 3, Nome = "Engenharia de cartões" },
        new() { Id = 4, Nome = "Papeis YciP" }
    ];

    /// <summary>Os mesmos 3 caixas do seed (dois na filial 1 e um na filial 2).</summary>
    public static List<Caixa> CriarCaixas() =>
    [
        new() { Id = 1, FilialId = 1, Nome = "Caixa 01" },
        new() { Id = 2, FilialId = 1, Nome = "Caixa 02" },
        new() { Id = 3, FilialId = 2, Nome = "Caixa 01" }
    ];

    /// <summary>
    /// Os mesmos 4 usuários do seed: um de cada situação do login.
    /// Recebe as filiais e os caixas para ligar cada usuário aos dele, como o banco faz.
    /// </summary>
    public static List<Usuario> CriarUsuarios(List<Filial> filiais, List<Caixa> caixas, DateTime agoraUtc)
    {
        // Atalhos para achar a filial e o caixa pelo id
        Filial F(int id) => filiais.Single(f => f.Id == id);
        Caixa C(int id) => caixas.Single(c => c.Id == id);

        return
        [
            // Gerente: não trabalha em caixa
            new() { Id = 1, Login = "ana", Nome = "Ana Carvalho", Cargo = "Gerente Geral",
                    PinHash = HashPin1234, Filial = F(1) },

            // Operador de caixa: entra normalmente
            new() { Id = 2, Login = "joao", Nome = "João Operador", Cargo = "Operador de Caixa",
                    PinHash = HashPin1234, Filial = F(2), Caixa = C(3) },

            // Desativado: não pode entrar
            new() { Id = 3, Login = "inativo", Nome = "Usuário Inativo", Cargo = "Operador de Caixa",
                    PinHash = HashPin1234, Filial = F(1), Caixa = C(1),
                    Ativo = false, MotivoInativacao = "Desligado da empresa" },

            // Bloqueado por 10 anos, igual ao seed, para continuar bloqueado durante os testes
            new() { Id = 4, Login = "bloqueado", Nome = "Usuário Bloqueado", Cargo = "Operador de Caixa",
                    PinHash = HashPin1234, Filial = F(1), Caixa = C(2),
                    BloqueadoAte = agoraUtc.AddYears(10) }
        ];
    }
}