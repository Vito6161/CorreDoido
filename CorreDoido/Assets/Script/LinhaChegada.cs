using UnityEngine;

public class LinhaChegada : MonoBehaviour
{
    private bool corridaFinalizada;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (corridaFinalizada)
            return;

        if (!other.CompareTag("Player"))
            return;

        // Procura o PlayerNetwork na cena.
        PlayerNetwork network =
            FindFirstObjectByType<PlayerNetwork>();

        if (network == null)
            return;

        // Verifica se quem chegou é o veículo local.
        if (!network.EhMeuVeiculo(other))
            return;

        corridaFinalizada = true;

        network.SolicitarVitoria();

        Debug.Log("Solicitação de chegada enviada!");
    }
}
