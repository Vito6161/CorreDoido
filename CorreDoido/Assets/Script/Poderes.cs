

using UnityEngine;
using System.Collections;

public class Poderes : MonoBehaviour
{
    [Header("Configurações")]
    public float tempoPowerUp;
    public float velPoweredUp;

    private PowerUpNetworkID powerUpID;
    private PlayerNetwork network;
    private PlayerMovement jogador;

    private SpriteRenderer sprite;
    private CapsuleCollider2D colisor;

    private bool coletado;

    private void Awake()
    {
        powerUpID = GetComponent<PowerUpNetworkID>();

        sprite = GetComponent<SpriteRenderer>();
        colisor = GetComponent<CapsuleCollider2D>();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (coletado || !other.CompareTag("Player"))
            return;

        jogador = other.GetComponent<PlayerMovement>();

        if (jogador == null)
            return;

        network = FindFirstObjectByType<PlayerNetwork>();

        if (network == null || powerUpID == null)
        {
            Debug.LogError("PlayerNetwork ou PowerUpNetworkID não encontrado!");
            return;
        }

        coletado = true;

        // Esconde temporariamente o poder.
        sprite.enabled = false;
        colisor.enabled = false;

        // Solicita a coleta ao servidor.
        network.EnviarColetaPoder(powerUpID.ID, this);

        Debug.Log("Aguardando confirmação do servidor...");
    }

    public void ConfirmarColeta()
    {
        if (jogador == null)
            return;

        Debug.Log("Poder confirmado! Aplicando efeito.");

        Poder(jogador);
    }

    public void RecusarColeta()
    {
        Debug.Log("Poder já coletado pelo adversário.");

        Destroy(gameObject);
    }

    private void Poder(PlayerMovement player)
    {
        int multiplicador =
            Random.Range(0, 2) == 0 ? -1 : 1;

        float variacaoVelocidade =
            velPoweredUp * multiplicador;

        StartCoroutine(
            TempoPowerUP(player, variacaoVelocidade)
        );
    }

    private IEnumerator TempoPowerUP(
        PlayerMovement player, float variacaoVelocidade)
    {
        player.velocidade += variacaoVelocidade;

        Debug.Log("Iniciou o efeito!");

        yield return new WaitForSeconds(tempoPowerUp);

        player.velocidade -= variacaoVelocidade;

        Debug.Log("Finalizou o efeito!");

        Destroy(gameObject);
    }
}

