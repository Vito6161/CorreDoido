using System.Collections.Generic;
using UnityEngine;
using System.Globalization;

public class PlayerNetwork : MonoBehaviour
{
    [Header("Veículos")]
    [SerializeField] private Rigidbody2D meuVeiculo;
    [SerializeField] private Rigidbody2D veiculoAdversario;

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
        // Ignora mensagens que não sejam do adversário.
        if (id != IDAdversario)
            return;

        // Ignora pacotes antigos ou repetidos.
        if (sequencia <= ultimaSequenciaRecebida)
            return;

        ultimaSequenciaRecebida = sequencia;

        posicaoAlvo = posicao;
        rotacaoAlvo = rotacao;

        // Posiciona o adversário na primeira mensagem.
        if (!recebeuPrimeiraPosicao)
        {
            veiculoAdversario.position = posicaoAlvo;
            veiculoAdversario.rotation = rotacaoAlvo;

            recebeuPrimeiraPosicao = true;
        }
    }

    private void AtualizarAdversario()
    {
        if (!recebeuPrimeiraPosicao)
            return;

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
}
