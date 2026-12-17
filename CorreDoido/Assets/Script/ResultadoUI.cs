using UnityEngine.SceneManagement;
using UnityEngine;
using TMPro;

public class ResultadoUI : MonoBehaviour
{
    [Header("Painel")]
    [SerializeField] private GameObject painelResultado;

    [Header("Resultado")]
    [SerializeField] private TextMeshProUGUI textoResultado;
    [SerializeField] private GameObject coroa;
    [SerializeField] private GameObject caveira;

    [Header("Rede")]
    [SerializeField] private PlayerNetwork playerNetwork;

    [SerializeField] private string cenaMatchmaking;


    private void Start()
    {
        painelResultado.SetActive(false);

        playerNetwork.AoFinalizarCorrida += MostrarResultado;
    }

    private void OnDestroy()
    {
        if (playerNetwork != null)
            playerNetwork.AoFinalizarCorrida -= MostrarResultado;
    }

    public void JogarNovamente()
    {
        UDPClient.Instance.SairDaPartida();
        SceneManager.LoadScene(cenaMatchmaking);
    }

    public void Sair()
    {
        UDPClient.Instance.SairDaPartida();
        SceneManager.LoadScene("MenuInicial");
    }

    private void MostrarResultado(int vencedor)
    {
        int meuID = UDPClient.Instance.PlayerID;

        painelResultado.SetActive(true);
        playerNetwork.CongelarVeiculos();

        if (vencedor == meuID)
        {
            textoResultado.text = "VITÓRIA!";
            coroa.SetActive(true);
            caveira.SetActive(false);
        }
        else
        {
            textoResultado.text = "DERROTA!";
            coroa.SetActive(false);
            caveira.SetActive(true);
        }
    }
}
