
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

    private void Start()
    {
        udpClient = UDPClient.Instance;

        if (udpClient == null)
        {
            Debug.LogError("UDPClient não encontrado!");
            return;
        }

        udpClient.AoAtualizarStatus += AtualizarStatus;
        udpClient.AoIniciarCorrida += IniciarCorrida;
    }

    private void OnDestroy()
    {
        if (udpClient == null) return;

        udpClient.AoAtualizarStatus -= AtualizarStatus;
        udpClient.AoIniciarCorrida -= IniciarCorrida;
    }

    public void Conectar()
    {
        if (udpClient == null) return;

        udpClient.ipServidor = inputIP.text;
        udpClient.Conectar();
    }

    public void FicarPronto()
    {
        if (udpClient == null) return;

        udpClient.FicarPronto();
    }

    private void AtualizarStatus(string mensagem)
    {
        textoStatus.text = mensagem;
    }

    private void IniciarCorrida()
    {
        SceneManager.LoadScene(cenaGameplay);
    }
}
