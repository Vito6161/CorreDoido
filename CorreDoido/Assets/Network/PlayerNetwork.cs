
using UnityEngine;
using System.Globalization;
using UnityEngine.SceneManagement;

public class PlayerNetwork : MonoBehaviour
{
    [Header("Referências")]
    private UDPClient udpClient;

    [SerializeField] private Rigidbody2D meuVeiculo;
    [SerializeField] private Rigidbody2D veiculoAdversario;

    [Header("Sincronização")]
    [SerializeField] private float intervaloEnvio = 0.05f;
    [SerializeField] private float velocidadeSuavizacao = 15f;

    private float tempoEnvio;

    private int sequenciaEnvio = 0;
    private int ultimaSequenciaRecebida = -1;

    private Vector2 posicaoAlvo;
    private float rotacaoAlvo;

    private bool recebeuPrimeiraPosicao;

    private void OnEnable()
    {
        if (udpClient != null)
        {
            udpClient.AoReceberPosicaoAdversario +=
                ReceberPosicaoAdversario;
        }

    }

    private void OnDisable()
    {
        if (udpClient != null)
        {
            udpClient.AoReceberPosicaoAdversario -=
                ReceberPosicaoAdversario;
        }
    
    }

    private void Start()
    {
        udpClient = UDPClient.Instance;
    }

    private void FixedUpdate()
    {
        if (udpClient == null)
            return;

        if (!udpClient.Conectado || !udpClient.CorridaIniciada)
            return;

        EnviarMinhaPosicao();
        AtualizarAdversario();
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
        int id,
        int sequencia,
        Vector2 posicao,
        float rotacao)
    {
        // Descarta pacotes antigos ou repetidos.
        if (sequencia <= ultimaSequenciaRecebida)
            return;

        ultimaSequenciaRecebida = sequencia;

        posicaoAlvo = posicao;
        rotacaoAlvo = rotacao;

        // Na primeira atualização, posiciona imediatamente.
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
}
