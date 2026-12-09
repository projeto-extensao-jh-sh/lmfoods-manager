using LMFoods.Manager.Acesso.Abstractions;
using LMFoods.Manager.Acesso.Domain;

namespace LMFoods.Manager.Acesso.Data.Mock;

/// <summary>
/// Repositório de usuários em memória. Faz o mesmo papel do SqlUsuarioRepository, mas sem banco.
/// Os dados somem quando o app fecha.
/// </summary>
internal sealed class MockUsuarioRepository : IUsuarioRepository
{
    // Trava para dois pedidos ao mesmo tempo não mexerem na lista juntos
    private readonly Lock _trava = new();

    // A "tabela" de usuários. Cada repositório novo começa com os dados do seed
    private readonly List<Usuario> _usuarios;

    /// <summary>
    /// Monta a lista de usuários com os dados de teste quando o repositório é criado.
    /// O relógio serve para calcular até quando o usuário "bloqueado" fica bloqueado.
    /// </summary>
    public MockUsuarioRepository(TimeProvider relogio)
    {
        var filiais = MockDados.CriarFiliais();
        var caixas = MockDados.CriarCaixas();
        _usuarios = MockDados.CriarUsuarios(filiais, caixas, relogio.GetUtcNow().UtcDateTime);
    }


    /// <summary>
    /// Procura o usuário pelo login digitado na tela.
    /// Devolve uma cópia do usuário ou null se o login não existir.
    /// </summary>
    public Task<Usuario?> ObterPorLoginAsync(string login, CancellationToken ct = default)
    {
        // pega a chave (se estiver com outro, espera aqui)
        lock (_trava)
        {
            // Sem diferença entre maiúscula e minúscula, igual ao SQL Server
            var usuario = _usuarios.FirstOrDefault(u =>
                string.Equals(u.Login, login, StringComparison.OrdinalIgnoreCase));

            return Task.FromResult(Copiar(usuario));
        }
    }


    /// <summary>
    /// Procura o usuário pelo número (id). Usado na tela do PIN, depois que o login já foi encontrado.
    /// Devolve uma cópia do usuário ou null se o id não existir.
    /// </summary>
    public Task<Usuario?> ObterPorIdAsync(int id, CancellationToken ct = default)
    {
        // pega a chave (se estiver com outro, espera aqui)
        lock (_trava)
        {
            var usuario = _usuarios.FirstOrDefault(u => u.Id == id);
            return Task.FromResult(Copiar(usuario));
        }
    }


    /// <summary>
    /// Guarda as tentativas erradas e o bloqueio do usuário depois de cada PIN digitado.
    /// É o que faz o bloqueio continuar valendo no próximo login.
    /// </summary>
    public Task SalvarTentativasAsync(Usuario usuario, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(usuario);

        // pega a chave (se estiver com outro, espera aqui)
        lock (_trava)
        {
            var indice = _usuarios.FindIndex(u => u.Id == usuario.Id);

            // Igual a um UPDATE sem linha: se o usuário não existe, não faz nada
            if (indice >= 0)
            {
                // Guarda uma cópia com as tentativas e o bloqueio novos
                _usuarios[indice] = Copiar(_usuarios[indice], usuario.TentativasFalhas, usuario.BloqueadoAte)!;
            }
        }

        return Task.CompletedTask;
    }


    /// <summary>
    /// Devolve uma cópia do usuário, e não o objeto da lista.
    /// Assim funciona igual ao banco: mudar o usuário só vale depois do SalvarTentativasAsync.
    /// </summary>
    private static Usuario? Copiar(Usuario? u) => u is null ? null : Copiar(u, u.TentativasFalhas, u.BloqueadoAte);

    // Cria um usuário novo igual ao original, trocando só as tentativas e o bloqueio
    private static Usuario Copiar(Usuario u, int tentativasFalhas, DateTime? bloqueadoAte) => new()
    {
        Id = u.Id,
        Login = u.Login,
        Nome = u.Nome,
        Cargo = u.Cargo,
        PinHash = u.PinHash,
        Filial = u.Filial,
        Caixa = u.Caixa,
        Ativo = u.Ativo,
        MotivoInativacao = u.MotivoInativacao,
        TentativasFalhas = tentativasFalhas,
        BloqueadoAte = bloqueadoAte
    };
}