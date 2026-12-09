using LMFoods.Manager.Acesso.Data;
using LMFoods.Manager.Acesso.Data.Mock;
using LMFoods.Manager.Acesso.Domain;
using LMFoods.Manager.Acesso.Security;

namespace LMFoods.Manager.Acesso.Tests.Unit;

/// <summary>
/// Confere se os dados em memória (Mock) são iguais aos dados de teste do banco (seed).
/// Se alguém mudar um e esquecer do outro, estes testes avisam.
/// </summary>
[Trait("Categoria", "Unitario")]
public sealed class MockDadosTests
{
    // Momento fixo usado como "agora", para o resultado ser sempre o mesmo
    private static readonly DateTime Agora = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    /// <summary>
    /// As 4 filiais do Seed, com os mesmos números e nomes.
    /// </summary>
    [Fact]
    public void CriarFiliais_TemAsMesmasFiliaisDoSeed()
    {
        var filiais = MockDados.CriarFiliais();

        // Mesmos dados de Seed/001_DadosTeste.sql
        string[] nomesDoSeed = ["Maderera Bozovich", "Metalurgia Maccaferri", "Engenharia de cartões", "Papeis YciP"];

        Assert.Equal(nomesDoSeed, filiais.OrderBy(f => f.Id).Select(f => f.Nome));
    }

    /// <summary>
    /// Os 3 caixas do seed: dois na filial 1 e um na filial 2.
    /// </summary>
    [Fact]
    public void CriarCaixas_TemOsMesmosCaixasDoSeed()
    {
        var caixas = MockDados.CriarCaixas();

        Assert.Equal(3, caixas.Count);
        Assert.Equal(2, caixas.Count(c => c.FilialId == 1));
        Assert.Single(caixas, c => c.FilialId == 2);
    }

    /// <summary>
    /// Tem um usuário para cada situação do login: gerente, operador, desativado e bloqueado.
    /// </summary>
    [Fact]
    public void CriarUsuarios_TemUmUsuarioDeCadaSituacao()
    {
        var usuarios = CriarUsuarios();

        // Gerente: ativo, sem bloqueio e sem caixa
        var ana = usuarios.Single(u => u.Login == "ana");
        Assert.True(ana.Ativo);
        Assert.False(ana.EstaBloqueado(Agora));
        Assert.Null(ana.Caixa);

        // Operador: ativo e com caixa
        var joao = usuarios.Single(u => u.Login == "joao");
        Assert.True(joao.Ativo);
        Assert.NotNull(joao.Caixa);

        // Desativado: não pode entrar
        Assert.False(usuarios.Single(u => u.Login == "inativo").Ativo);

        // Bloqueado: continua bloqueado mesmo daqui a um ano
        Assert.True(usuarios.Single(u => u.Login == "bloqueado").EstaBloqueado(Agora.AddYears(1)));
    }

    /// <summary>
    /// Mesma regra da FK composta do banco: o caixa do usuário tem que ser da filial dele.
    /// </summary>
    [Fact]
    public void CriarUsuarios_CaixaEhDaMesmaFilialDoUsuario()
    {
        var usuariosComCaixa = CriarUsuarios().Where(u => u.Caixa is not null);

        Assert.All(usuariosComCaixa, u => Assert.Equal(u.Filial.Id, u.Caixa!.FilialId));
    }

    /// <summary>
    /// Mesma regra do CHECK do banco: usuário desativado precisa ter o motivo preenchido.
    /// </summary>
    [Fact]
    public void CriarUsuarios_InativoTemMotivo()
    {
        var inativos = CriarUsuarios().Where(u => !u.Ativo);

        Assert.All(inativos, u => Assert.False(string.IsNullOrWhiteSpace(u.MotivoInativacao)));
    }

    /// <summary>
    /// O hash do Mock aceita o PIN 1234, então os usuários de teste conseguem entrar.
    /// </summary>
    [Fact]
    public void HashPin1234_AceitaOPin1234()
    {
        Assert.True(new BCryptPinHasher().Verificar("1234", MockDados.HashPin1234));
    }

    /// <summary>
    /// O hash do Mock é o mesmo que está escrito no seed do banco.
    /// Lê o arquivo .sql que fica guardado dentro da DLL do Acesso.Data.
    /// </summary>
    [Fact]
    public void HashPin1234_IgualAoDoSeed()
    {
        var assembly = AcessoDataAssembly.Assembly;

        // Procura o seed pelo nome do arquivo dentro da DLL
        var nomeSeed = assembly.GetManifestResourceNames().Single(n => n.EndsWith(".Seeds.001_DadosTeste.sql"));

        using var leitor = new StreamReader(assembly.GetManifestResourceStream(nomeSeed)!);
        var textoSeed = leitor.ReadToEnd();

        Assert.Contains(MockDados.HashPin1234, textoSeed);
    }


    // Atalho: monta os usuários com as filiais e os caixas, como o repositório faz
    private static List<Usuario> CriarUsuarios() =>
        MockDados.CriarUsuarios(MockDados.CriarFiliais(), MockDados.CriarCaixas(), Agora);
}