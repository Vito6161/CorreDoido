
using UnityEngine;
using System;
using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Globalization;

public class UDPClient : MonoBehaviour
{
    [Header("Servidor")]
    [SerializeField] public string ipServidor;
    [SerializeField] private int portaServidor = 9050;

    private int playerID = -1;

    private UdpClient cliente;
    private IPEndPoint destinoServidor;

    private Thread threadRecepcao;
    private volatile bool clienteAtivo;

    private ConcurrentQueue<string> filaRespostas =
        new ConcurrentQueue<string>();

    private string status = "Desconectado";

    private bool conectado;
    private bool aguardandoResposta;

    private int tentativas;
    private const int maxTentativas = 5;
    private float proximaTentativa;

    private bool podeFicarPronto;
    private bool pronto;
    private string statusPartida = "";

    public event Action<int, int, Vector2, float> AoReceberPosicaoAdversario;
    public event Action<int> AoReceberColetaPoder;
    public event Action<int> AoColetarPoderConfirmado;
    public event Action<int> AoColetarPoderRejeitado;

    public event Action<int> AoFinalizarCorrida;

    public event Action<int> AoEliminarJogador;

    public event Action<string> AoAtualizarStatus;
    public event Action AoPrepararPartida;
    public event Action<string> AoAtualizarContagem;
    public event Action AoIniciarCorrida;

    private bool corridaIniciada;

    public bool Conectado
    {
        get { return conectado; }
    }

    public bool CorridaIniciada
    {
        get { return corridaIniciada; }
    }

    public int PlayerID
    {
        get { return playerID; }
    }
    
    public static UDPClient Instance
    {
        get { return instance; }
    }

    private static UDPClient instance;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;

        DontDestroyOnLoad(gameObject);
    }


    private void IniciarCliente()
    {
        try
        {
            // Cria o cliente UDP usando uma porta local automática.
            cliente = new UdpClient(0);

            clienteAtivo = true;

            // Inicia a thread responsável por receber respostas.
            threadRecepcao = new Thread(ReceberMensagens);
            threadRecepcao.IsBackground = true;
            threadRecepcao.Start();

            Debug.Log("Cliente UDP iniciado.");
        }
        catch (Exception e)
        {
            status = "Erro ao iniciar cliente";
            Debug.LogError(e.Message);
        }
    }

    public void Conectar()
    {
        if (conectado || aguardandoResposta)
            return;

        playerID = 0;
        corridaIniciada = false;
        aguardandoResposta = false;
        tentativas = 0;

        // Valida o endereço IP.
        if (!IPAddress.TryParse(ipServidor, out IPAddress endereco))
        {
            status = "Endereço IP inválido";
            return;
        }

        try
        {
            destinoServidor = new IPEndPoint(
                endereco,
                portaServidor
            );

            if (cliente == null)
                IniciarCliente();

            if (cliente == null)
                return;

            conectado = false;
            aguardandoResposta = true;
            tentativas = 0;

            status = "Tentando conectar...";

            EnviarPedidoConexao();
        }
        catch (Exception e)
        {
            status = "Erro na conexão";
            Debug.LogError(e.Message);
        }
    }

    public void EnviarMensagem(string mensagem)
    {
        if (!conectado || cliente == null)
            return;

        try
        {
            byte[] dados = Encoding.UTF8.GetBytes(mensagem);

            cliente.Send(
                dados,
                dados.Length,
                destinoServidor
            );
        }
        catch (Exception e)
        {
            Debug.LogError("Erro ao enviar mensagem: " + e.Message);
        }
    }

    private void EnviarPedidoConexao()
    {
        if (!clienteAtivo || cliente == null)
            return;

        try
        {
            byte[] dados = Encoding.UTF8.GetBytes(
                "CONNECT_REQUEST"
            );

            cliente.Send(
                dados,
                dados.Length,
                destinoServidor
            );

            tentativas++;

            Debug.Log("Pedido de conexão enviado. Tentativa: " + tentativas);

            // Caso a resposta não chegue, tenta novamente.
            proximaTentativa = Time.time + 2f;
        }
        catch (Exception e)
        {
            status = "Erro ao enviar pedido";
            aguardandoResposta = false;

            Debug.LogError(e.Message);
        }
    }

    private void ReceberMensagens()
    {
        while (clienteAtivo)
        {
            try
            {
                IPEndPoint remetente = new IPEndPoint(
                    IPAddress.Any,
                    0
                );

                byte[] dados = cliente.Receive(ref remetente);

                string mensagem = Encoding.UTF8.GetString(dados);

                // Só aceita respostas do servidor esperado.
                if (remetente.Equals(destinoServidor))
                {
                    filaRespostas.Enqueue(mensagem);
                }
            }
            catch (ObjectDisposedException)
            {
                break;
            }
            catch (SocketException)
            {
                if (clienteAtivo)
                    filaRespostas.Enqueue("NETWORK_ERROR");

                break;
            }
            catch (Exception e)
            {
                if (clienteAtivo)
                    filaRespostas.Enqueue("ERROR: " + e.Message);

                break;
            }
        }
    }

    private void Update()
    {
        // Processa as respostas na thread principal.
        while (filaRespostas.TryDequeue(out string resposta))
        {
            ProcessarResposta(resposta);
        }

        // Reenvia o pedido caso a resposta não tenha chegado.
        if (aguardandoResposta && Time.time >= proximaTentativa)
        {
            if (tentativas < maxTentativas)
            {
                EnviarPedidoConexao();
            }
            else
            {
                aguardandoResposta = false;
                status = "Servidor não respondeu";

                Debug.LogWarning(status);
            }
        }
    }

    
    
    private void ProcessarResposta(string resposta)
    {
        Debug.Log("Mensagem do servidor: " + resposta);

        string[] partes = resposta.Split('|');

        switch (partes[0])
        {
            case "CONNECTION_ACCEPTED":

                if (partes.Length >= 2 &&
                    int.TryParse(partes[1], out int id))
                {
                    playerID = id;
                    conectado = true;
                    aguardandoResposta = false;

                    status = "Conectado! ID: " + playerID;
                    AoAtualizarStatus?.Invoke(status);
                }

                break;

            case "SERVER_FULL":

                conectado = false;
                aguardandoResposta = false;
                status = "Servidor cheio";
                AoAtualizarStatus?.Invoke(status);

                break;

            case "WAITING_PLAYER":

                statusPartida = "Aguardando outro jogador...";
                AoAtualizarStatus?.Invoke(statusPartida);

                break;

            case "PREPARING":

                statusPartida = "Partida encontrada! Fique pronto.";
                podeFicarPronto = true;
                pronto = false;

                AoAtualizarStatus?.Invoke(statusPartida);
                AoPrepararPartida?.Invoke();

                break;

            case "PLAYER_READY":

                if (partes.Length >= 2)
                {
                    statusPartida = "Jogador " + partes[1] + " está pronto!";
                    AoAtualizarStatus?.Invoke(statusPartida);
                }

                break;

            case "START_COUNTDOWN":

                if (partes.Length >= 2)
                {
                    statusPartida = "Corrida começa em " + partes[1];

                    AoAtualizarContagem?.Invoke(partes[1]);
                    AoAtualizarStatus?.Invoke(statusPartida);
                }

                break;

            case "GAME_START":

                corridaIniciada = true;
                statusPartida = "CORRIDA INICIADA!";
                podeFicarPronto = false;

                AoIniciarCorrida?.Invoke();

                Debug.Log("A corrida começou!");

                break;

            case "NETWORK_ERROR":

                status = "Erro na comunicação";
                AoAtualizarStatus?.Invoke(status);
                break;

            case "PLAYER_POSITION":

                if (partes.Length == 6 &&
                    int.TryParse(partes[1], out int idAdversario) &&
                    int.TryParse(partes[2], out int sequencia) &&
                    float.TryParse(partes[3], NumberStyles.Float,
                        CultureInfo.InvariantCulture, out float x) &&
                    float.TryParse(partes[4], NumberStyles.Float,
                        CultureInfo.InvariantCulture, out float y) &&
                    float.TryParse(partes[5], NumberStyles.Float,
                        CultureInfo.InvariantCulture, out float rotacao))
                {
                    if (idAdversario != playerID)
                    {
                        AoReceberPosicaoAdversario?.Invoke(
                            idAdversario,
                            sequencia,
                            new Vector2(x, y),
                            rotacao
                        );
                    }
                }

                break;

                case "POWER_PICKUP":

                    if (partes.Length >= 2 &&
                        int.TryParse(partes[1], out int idPoder))
                    {
                        AoReceberColetaPoder?.Invoke(idPoder);
                        Debug.Log("Adversário coletou o poder: " + idPoder);
                    }

                    break;

                case "POWER_PICKUP_ACCEPTED":
                {
                    if (partes.Length >= 2 && int.TryParse(partes[1], out int idPoderAccepted))
                    {
                        AoColetarPoderConfirmado?.Invoke(idPoderAccepted);
                        Debug.Log("Servidor confirmou a coleta do poder: " + idPoderAccepted);
                    }
                    break;
                }

                case "POWER_PICKUP_REJECTED":
                {
                    if (partes.Length >= 2 &&
                        int.TryParse(partes[1], out int idPoderRejeitado))
                    {
                        AoColetarPoderRejeitado?.Invoke(idPoderRejeitado);
                        Debug.Log("Servidor rejeitou a coleta do poder: " + idPoderRejeitado);
                    }
                    break;
                }

                case "RACE_FINISHED":
                {
                    if (partes.Length >= 2 &&
                        int.TryParse(partes[1], out int vencedor))
                    {
                        corridaIniciada = false;

                        AoFinalizarCorrida?.Invoke(vencedor);

                        Debug.Log("Corrida finalizada! Vencedor: " + vencedor);
                    }

                    break;
                }

                case "PLAYER_ELIMINATED":
                {
                    if (partes.Length >= 2 &&
                        int.TryParse(partes[1], out int jogadorEliminado))
                    {
                        corridaIniciada = false;

                        AoEliminarJogador?.Invoke(jogadorEliminado);

                        Debug.Log("Jogador eliminado: " + jogadorEliminado);
                    }

                    break;
                }

                case "MATCH_CLOSING":
                {
                    Debug.Log("O servidor ainda está encerrando a partida anterior. Aguarde.");
                    break;
                }

            default:

                status = resposta;
                AoAtualizarStatus?.Invoke(status);
                break;
        }
    }


    
    private void OnGUI()
    {
        GUILayout.BeginArea(new Rect(10, 10, 300, 250));

        GUILayout.Label("=== CLIENTE UDP ===");

        GUILayout.Label("IP do servidor:");
        ipServidor = GUILayout.TextField(ipServidor);

        GUILayout.Label("Porta:");
        string textoPorta = GUILayout.TextField(
            portaServidor.ToString()
        );

        if (int.TryParse(textoPorta, out int novaPorta)
            && novaPorta > 0 && novaPorta <= 65535)
        {
            portaServidor = novaPorta;
        }

        GUILayout.Space(10);

        if (!conectado && !aguardandoResposta)
        {
            if (GUILayout.Button("Conectar"))
            {
                Conectar();
            }
        }

        GUILayout.Label("Status: " + status);

        if (conectado)
        {
            GUILayout.Label("Meu ID: " + playerID);
            GUILayout.Label(statusPartida);
        }

        if (podeFicarPronto && !pronto)
        {
            if (GUILayout.Button("Estou pronto!"))
            {
                pronto = true;
                podeFicarPronto = false;

                EnviarMensagem("PLAYER_READY");

                statusPartida = "Aguardando o outro jogador...";
            }
        }

        if (conectado)
        {
            GUILayout.Label("Meu ID: " + playerID);
        }

        if (aguardandoResposta)
        {
            GUILayout.Label(
                "Tentativa: " + tentativas + " / " + maxTentativas
            );
        }

        GUILayout.EndArea();
    }

    

    private void OnDestroy()
    {
        if (instance == this)
        {
            PararCliente();
            instance = null;
        }
    }

    private void OnApplicationQuit()
    {
        PararCliente();
    }

    private void PararCliente()
    {
        if (!clienteAtivo)
            return;

        clienteAtivo = false;

        if (cliente != null)
        {
            cliente.Close();
            cliente = null;
        }

        if (threadRecepcao != null && threadRecepcao.IsAlive)
        {
            threadRecepcao.Join(500);
            threadRecepcao = null;
        }

        conectado = false;
        aguardandoResposta = false;

        corridaIniciada = false;

        Debug.Log("Cliente UDP encerrado.");
    }

    public void SairDaPartida()
    {
        if (conectado && cliente != null)
        {
            EnviarMensagem("LEAVE_MATCH");
        }

        PararCliente();

        conectado = false;
        aguardandoResposta = false;
        corridaIniciada = false;

        Debug.Log("Saí da partida. Cliente desconectado.");
    }

    public void FicarPronto()
    {
        if (!conectado || !podeFicarPronto || pronto)
            return;

        pronto = true;
        podeFicarPronto = false;

        EnviarMensagem("PLAYER_READY");

        statusPartida = "Aguardando o outro jogador...";
        AoAtualizarStatus?.Invoke(statusPartida);
    }
}
