using System.Collections.Generic;
using UnityEngine;
using System.Globalization;

public class PlayerNetwork : MonoBehaviour
{
    [Header("Veículos")]
    [SerializeField] private Rigidbody2D veiculo1;
    [SerializeField] private Rigidbody2D veiculo2;
    private Animator animAdversario;
    private Vector2 ultimaPosicaoRecebida;
    private bool erroConfiguracao = false;

    [Header("Câmeras")]
    [SerializeField] private Camera camera1;
    [SerializeField] private Camera camera2;

    private Rigidbody2D meuVeiculo;
    private Rigidbody2D veiculoAdversario;

    [Header("Sincronização")]
    [SerializeField] private float intervaloEnvio = 0.05f;
    [SerializeField] private float velocidadeSuavizacao = 15f;

    private Dictionary<int, Poderes> coletasPendentes =
    new Dictionary<int, Poderes>();

    private Dictionary<int, float> proximoReenvio =
        new Dictionary<int, float>();

    [SerializeField] private float intervaloReenvio = 0.5f;

    private UDPClient udpClient;

    public event System.Action<int> AoEliminarJogador;

    private float proximoReenvioVitoria;

    private bool solicitouVitoria;

    public event System.Action<int> AoFinalizarCorrida;

    private float tempoEnvio;
    private int sequenciaEnvio;
    private int ultimaSequenciaRecebida = -1;

    private Vector2 posicaoAlvo;
    private float rotacaoAlvo;

    private bool recebeuPrimeiraPosicao;

    private bool jogadoresConfigurados;

    private RigidbodyConstraints2D restricoesVeiculo1;
    private RigidbodyConstraints2D restricoesVeiculo2;
    private bool restricoesSalvas = false;

    private int IDAdversario
    {
        get
        {
            return udpClient.PlayerID == 1 ? 2 : 1;
        }
    }

    private void OnEnable()
    {
        udpClient = UDPClient.Instance;

        if (udpClient != null)
        {
            udpClient.AoReceberPosicaoAdversario +=
                ReceberPosicaoAdversario;

            udpClient.AoReceberColetaPoder +=
                ReceberColetaPoder;

            udpClient.AoColetarPoderConfirmado += ConfirmarColetaPoder;
            udpClient.AoColetarPoderRejeitado += RejeitarColetaPoder;
            udpClient.AoFinalizarCorrida += FinalizarCorrida;
            udpClient.AoEliminarJogador += ReceberEliminacao;
        }
        else
        {
            Debug.LogError("UDPClient não encontrado!");
        }
    }

    private void OnDisable()
    {
        if (udpClient != null)
        {
            udpClient.AoReceberPosicaoAdversario -=
                ReceberPosicaoAdversario;

            udpClient.AoReceberColetaPoder -=
                ReceberColetaPoder;

            udpClient.AoColetarPoderConfirmado -= ConfirmarColetaPoder;
            udpClient.AoColetarPoderRejeitado -= RejeitarColetaPoder;
            udpClient.AoFinalizarCorrida -= FinalizarCorrida;
            udpClient.AoEliminarJogador -= ReceberEliminacao;
        }
    }

    private void ReceberEliminacao(int jogadorEliminado)
    {
        solicitouVitoria = false;

        coletasPendentes.Clear();
        proximoReenvio.Clear();

        Debug.Log("Jogador eliminado: " + jogadorEliminado);

        AoEliminarJogador?.Invoke(jogadorEliminado);
    }

    private void FixedUpdate()
    {
        if (udpClient == null || !udpClient.Conectado)
            return;

        AtualizarSolicitacaoVitoria();

        if (!udpClient.CorridaIniciada)
            return;

        if (!jogadoresConfigurados)
        {
            if (erroConfiguracao)
                return;

            ConfigurarJogadores();

            if (meuVeiculo == null || veiculoAdversario == null)
            {
                erroConfiguracao = true;
                return;
            }

            jogadoresConfigurados = true;
        }

        EnviarMinhaPosicao();

        AtualizarAdversario();
        AtualizarColetasPendentes();
    }

    public void EnviarColetaPoder(int id, Poderes poder)
    {
        if (udpClient == null || !udpClient.Conectado)
            return;

        // Evita enviar várias solicitações para o mesmo objeto.
        if (coletasPendentes.ContainsKey(id))
            return;

        coletasPendentes.Add(id, poder);

        // Permite o primeiro envio imediatamente.
        proximoReenvio[id] = Time.time;

        udpClient.EnviarMensagem("POWER_PICKUP|" + id);

        Debug.Log("Solicitando coleta do poder: " + id);
    }

    private void ConfirmarColetaPoder(int id)
    {
        if (!coletasPendentes.TryGetValue(id, out Poderes poder))
            return;

        coletasPendentes.Remove(id);
        proximoReenvio.Remove(id);

        if (poder != null)
            poder.ConfirmarColeta();

        Debug.Log("Coleta confirmada: " + id);
    }

    private void RejeitarColetaPoder(int id)
    {
        if (!coletasPendentes.TryGetValue(id, out Poderes poder))
            return;

        coletasPendentes.Remove(id);
        proximoReenvio.Remove(id);

        if (poder != null)
            poder.RecusarColeta();

        Debug.Log("Coleta rejeitada: " + id);
    }

    private void ReceberColetaPoder(int id)
    {
        PowerUpNetworkID[] poderes =
            FindObjectsByType<PowerUpNetworkID>(
                FindObjectsSortMode.None
            );

        foreach (PowerUpNetworkID poder in poderes)
        {
            if (poder.ID == id)
            {
                Destroy(poder.gameObject);
                break;
            }
        }
    }

    private void AtualizarColetasPendentes()
    {
        List<int> ids = new List<int>(coletasPendentes.Keys);

        foreach (int id in ids)
        {
            if (Time.time < proximoReenvio[id])
                continue;

            udpClient.EnviarMensagem("POWER_PICKUP|" + id);

            proximoReenvio[id] = Time.time + intervaloReenvio;

            Debug.Log("Reenviando solicitação de coleta: " + id);
        }
    }

    private void EnviarMinhaPosicao()
    {
        tempoEnvio += Time.fixedDeltaTime;

        if (tempoEnvio < intervaloEnvio)
            return;

        tempoEnvio = 0f;

        Vector2 posicao = meuVeiculo.position;
        float rotacao = meuVeiculo.rotation;

        string mensagem =
            "PLAYER_POSITION|" +
            sequenciaEnvio + "|" +
            posicao.x.ToString(CultureInfo.InvariantCulture) + "|" +
            posicao.y.ToString(CultureInfo.InvariantCulture) + "|" +
            rotacao.ToString(CultureInfo.InvariantCulture);

        udpClient.EnviarMensagem(mensagem);

        sequenciaEnvio++;
    }

    
    private void ReceberPosicaoAdversario(
        int id, int sequencia, Vector2 posicao, float rotacao)
    {
        // Aguarda a configuração dos veículos.
        if (!jogadoresConfigurados)
            return;

        // Ignora mensagens que não sejam do adversário.
        if (id != IDAdversario)
            return;

        // Ignora pacotes antigos ou repetidos.
        if (sequencia <= ultimaSequenciaRecebida)
            return;

        ultimaSequenciaRecebida = sequencia;

        posicaoAlvo = posicao;
        rotacaoAlvo = rotacao;

        // Inicializa o veículo na primeira mensagem.
        if (!recebeuPrimeiraPosicao)
        {
            ultimaPosicaoRecebida = posicao;

            veiculoAdversario.position = posicao;
            veiculoAdversario.rotation = rotacao;

            animAdversario.SetBool("isWalking", false);

            recebeuPrimeiraPosicao = true;
            return;
        }

        // Verifica se houve deslocamento desde o último pacote.
        bool estaSeMovendo = Vector2.Distance(
            posicao,
            ultimaPosicaoRecebida
        ) > 0.01f;

        animAdversario.SetBool("isWalking", estaSeMovendo);

        ultimaPosicaoRecebida = posicao;
    }


    private void AtualizarAdversario()
    {
        if (!recebeuPrimeiraPosicao)
            return;

        float diferencaX = posicaoAlvo.x - veiculoAdversario.position.x;

        Vector3 escala = veiculoAdversario.transform.localScale;

        if (diferencaX > 0.01f)
            escala.x = Mathf.Abs(escala.x);
        else if (diferencaX < -0.01f)
            escala.x = -Mathf.Abs(escala.x);

        veiculoAdversario.transform.localScale = escala;


        float fator = 1f - Mathf.Exp(
            -velocidadeSuavizacao * Time.fixedDeltaTime
        );

        Vector2 novaPosicao = Vector2.Lerp(
            veiculoAdversario.position,
            posicaoAlvo,
            fator
        );

        float novaRotacao = Mathf.LerpAngle(
            veiculoAdversario.rotation,
            rotacaoAlvo,
            fator
        );

        bool estaSeMovendo = Vector2.Distance(
            posicaoAlvo,
            ultimaPosicaoRecebida
        ) > 0.01f;

        veiculoAdversario.MovePosition(novaPosicao);
        veiculoAdversario.MoveRotation(novaRotacao);
    }

    private void FinalizarCorrida(int vencedor)
    {
        solicitouVitoria = false;

        Debug.Log("Corrida encerrada! Vencedor: " + vencedor);

        // Limpa as coletas que ainda estavam aguardando confirmação.
        coletasPendentes.Clear();
        proximoReenvio.Clear();

        AoFinalizarCorrida?.Invoke(vencedor);
    }

    public bool EhMeuVeiculo(Collider2D colisor)
    {
        return colisor.attachedRigidbody == meuVeiculo;
    }

    public void SolicitarVitoria()
    {
        if (solicitouVitoria)
            return;

        if (udpClient == null ||
            !udpClient.Conectado ||
            !udpClient.CorridaIniciada)
            return;

        solicitouVitoria = true;

        udpClient.EnviarMensagem("FINISH_REQUEST");

        Debug.Log("Solicitação de vitória enviada ao servidor.");
    }

    private void AtualizarSolicitacaoVitoria()
    {
        if (!solicitouVitoria || udpClient == null)
            return;

        if (Time.time < proximoReenvioVitoria)
            return;

        udpClient.EnviarMensagem("FINISH_REQUEST");

        proximoReenvioVitoria = Time.time + intervaloReenvio;

        Debug.Log("Reenviando solicitação de chegada.");
    }

    public void SairDaPartida()
    {
        if (udpClient != null)
        {
            udpClient.SairDaPartida();
        }
    }

    
    private void ConfigurarJogadores()
    {
        // Verifica as referências do Inspector.
        if (veiculo1 == null || veiculo2 == null ||
            camera1 == null || camera2 == null)
        {
            Debug.LogError("PlayerNetwork: faltam referências no Inspector!");
            return;
        }

        PlayerMovement movimento1 = veiculo1.GetComponent<PlayerMovement>();
        PlayerMovement movimento2 = veiculo2.GetComponent<PlayerMovement>();

        if (movimento1 == null || movimento2 == null)
        {
            Debug.LogError("PlayerNetwork: os veículos precisam ter PlayerMovement!");
            return;
        }

        Animator animator1 = veiculo1.GetComponent<Animator>();
        Animator animator2 = veiculo2.GetComponent<Animator>();

        if (animator1 == null || animator2 == null)
        {
            Debug.LogError("PlayerNetwork: os veículos precisam ter Animator!");
            return;
        }

        int meuID = udpClient.PlayerID;

        if (meuID == 1)
        {
            meuVeiculo = veiculo1;
            veiculoAdversario = veiculo2;
            animAdversario = animator2;
        }
        else if (meuID == 2)
        {
            meuVeiculo = veiculo2;
            veiculoAdversario = veiculo1;
            animAdversario = animator1;
        }
        else
        {
            Debug.LogError("ID de jogador inválido: " + meuID);
            return;
        }

        // Configura a física do veículo remoto.
        veiculoAdversario.gravityScale = 0f;
        veiculoAdversario.linearVelocity = Vector2.zero;

        // Define quem controla cada veículo.
        movimento1.DefinirControleLocal(meuID == 1);
        movimento2.DefinirControleLocal(meuID == 2);

        // Ativa somente a câmera local.
        camera1.gameObject.SetActive(meuID == 1);
        camera2.gameObject.SetActive(meuID == 2);

        // Reinicia a sincronização.
        ultimaSequenciaRecebida = -1;
        recebeuPrimeiraPosicao = false;
        tempoEnvio = 0f;
        sequenciaEnvio = 0;

        posicaoAlvo = veiculoAdversario.position;
        rotacaoAlvo = veiculoAdversario.rotation;

        Debug.Log("Veículo local configurado. ID: " + meuID);
    }

    public void CongelarVeiculos()
    {
        if (!restricoesSalvas)
        {
            restricoesVeiculo1 = veiculo1.constraints;
            restricoesVeiculo2 = veiculo2.constraints;

            restricoesSalvas = true;
        }

        veiculo1.linearVelocity = Vector2.zero;
        veiculo2.linearVelocity = Vector2.zero;

        veiculo1.angularVelocity = 0f;
        veiculo2.angularVelocity = 0f;

        veiculo1.constraints = RigidbodyConstraints2D.FreezeAll;
        veiculo2.constraints = RigidbodyConstraints2D.FreezeAll;
    }

    public void DescongelarVeiculos()
    {
        if (!restricoesSalvas)
            return;

        veiculo1.constraints = restricoesVeiculo1;
        veiculo2.constraints = restricoesVeiculo2;

        restricoesSalvas = false;
    }
}
