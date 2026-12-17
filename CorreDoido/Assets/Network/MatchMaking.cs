
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

public class MatchmakingUI : MonoBehaviour
{
    [Header("Referências")]
    [SerializeField] private TMP_InputField inputIP;
    [SerializeField] private TMP_Text textoStatus;

    [Header("Cenas")]
    [SerializeField] private string cenaGameplay;

    private UDPClient udpClient;

    [SerializeField] private GameObject painelPronto;
    [SerializeField] private GameObject indicadorPronto;
    [SerializeField] private TMP_Text textoContagem;
    [SerializeField] private GameObject painelPreto;
     

    private void Start()
    {
        udpClient = UDPClient.Instance;
        textoStatus.text = "Desconectado";

        if (udpClient == null)
        {
            Debug.LogError("UDPClient não encontrado!");
            return;
        }

        udpClient.AoAtualizarStatus += AtualizarStatus;
        udpClient.AoIniciarCorrida += IniciarCorrida;
        udpClient.AoAtualizarContagem += AtualizarContagem;

        painelPronto.SetActive(false);
        indicadorPronto.SetActive(false);
        textoContagem.gameObject.SetActive(false);
        painelPreto.SetActive(false);

        udpClient.AoPrepararPartida += MostrarBotaoPronto;
        if (udpClient.PartidaEmPreparacao && udpClient.PodeFicarPronto)
        {
            MostrarBotaoPronto();
        }
    }

    private void OnDestroy()
    {
        if (udpClient == null) return;

        udpClient.AoAtualizarStatus -= AtualizarStatus;
        udpClient.AoIniciarCorrida -= IniciarCorrida;
        udpClient.AoPrepararPartida -= MostrarBotaoPronto;
        udpClient.AoAtualizarContagem -= AtualizarContagem;
    }

    private void MostrarBotaoPronto()
    {
        painelPronto.SetActive(true);
    }

    public void Conectar()
    {
        if (udpClient == null) return;

        udpClient.ipServidor = inputIP.text;
        udpClient.Conectar();
    }

    public void FicarPronto()
    {
        if (udpClient == null || !udpClient.PodeFicarPronto)
            return;

        udpClient.FicarPronto();

        indicadorPronto.SetActive(true);
        painelPronto.SetActive(false);
    }

    private void AtualizarStatus(string mensagem)
    {
        textoStatus.text = mensagem;
    }

    private void IniciarCorrida()
    {
        indicadorPronto.SetActive(false);
        textoContagem.gameObject.SetActive(false);
        painelPreto.SetActive(false);

        SceneManager.LoadScene(cenaGameplay);
    }

    private void AtualizarContagem(string numero)
    {
        textoContagem.text = numero;
        textoContagem.gameObject.SetActive(true);
        painelPreto.SetActive(true);
    }
}
