using LMFoods.Manager.Acesso.Abstractions;
using LMFoods.Manager.Acesso.Domain;

namespace LMFoods.Manager.Acesso.Data.Mock;

/// <summary>
/// Sessões (login e logout) em memória. Faz o mesmo papel do SqlSessaoUsuarioRepository, mas sem banco.
/// </summary>
internal sealed class MockSessaoUsuarioRepository(TimeProvider relogio) : ISessaoUsuarioRepository
{
    // Trava para dois pedidos ao mesmo tempo não mexerem na lista juntos
    // Funciona como a chave de um banheiro com uma única chave. 
    // Quem quer entrar pega a chave, e quem chega enquanto a chave está com alguém espera na porta. 
    // Quando a pessoa sai, devolve a chave e o próximo entra.
    private readonly Lock _trava = new();

    // A "tabela" de sessões. Começa vazia
    private readonly List<SessaoUsuario> _sessoes = [];

    // Faz o papel do IDENTITY do banco: cada sessão nova ganha o próximo número
    private int _ultimoId;


    /// <summary>
    /// Abre uma sessão nova quando o usuário entra no sistema.
    /// Guarda quem entrou, em qual caixa e a hora, e devolve o número da sessão
    /// (a tela guarda esse número para usar depois no logout).
    /// </summary>
    public Task<int> AbrirAsync(int usuarioId, int? caixaId, CancellationToken ct = default)
    {
        // pega a chave (se estiver com outro, espera aqui)
        lock (_trava)
        {
            _ultimoId++;

            _sessoes.Add(new SessaoUsuario
            {
                Id = _ultimoId,
                UsuarioId = usuarioId,
                CaixaId = caixaId,
                // No banco quem preenche é o SYSUTCDATETIME(); aqui é o relógio, também em UTC
                DataHoraLogin = relogio.GetUtcNow().UtcDateTime
            });

            return Task.FromResult(_ultimoId);
        }
    }


    /// <summary>
    /// Fecha a sessão quando o usuário sai do sistema, colocando a hora de saída.
    /// Devolve true se deu certo e false se a sessão não existe ou já estava fechada.
    /// </summary>
    public Task<bool> EncerrarAsync(int idSessao, CancellationToken ct = default)
    {
        // pega a chave (se estiver com outro, espera aqui)
        lock (_trava)
        {
            var indice = _sessoes.FindIndex(s => s.Id == idSessao);

            // Não existe ou já foi encerrada: devolve false, igual ao repositório SQL
            if (indice < 0 || !_sessoes[indice].Aberta)
                return Task.FromResult(false);

            var sessao = _sessoes[indice];

            // A sessão não pode ser alterada (init), então troca por uma cópia com a hora de saída
            _sessoes[indice] = new SessaoUsuario
            {
                Id = sessao.Id,
                UsuarioId = sessao.UsuarioId,
                CaixaId = sessao.CaixaId,
                DataHoraLogin = sessao.DataHoraLogin,
                DataHoraLogout = relogio.GetUtcNow().UtcDateTime
            };

            return Task.FromResult(true);
        }
    }
}