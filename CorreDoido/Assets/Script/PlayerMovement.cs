
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : MonoBehaviour
{
    [Header("Movimentação")]
    [SerializeField] public float velocidade = 5f;
    [SerializeField] public float forcaPulo = 10f;

    [Header("Inércia")]
    [SerializeField] public float desaceleracao = 10f;

    [Header("GroundCheck")]
    [SerializeField] private Transform groundCheck;
    [SerializeField] private float raioGroundCheck = 0.2f;
    [SerializeField] private LayerMask groundLayer;

    private Animator anim => GetComponent<Animator>();

    private Rigidbody2D rb;
    private float movimento;

    private bool estaNoChao;
    private int pulosRestantes = 2;

    private bool controleLocal = false;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }


    private void Update()
    {
        if (!controleLocal)
            return;
        // Movimentação horizontal
        movimento = 0f;

        if (Keyboard.current != null)
        {
            if (Keyboard.current.aKey.isPressed ||
                Keyboard.current.leftArrowKey.isPressed)
                movimento = -1f;

            if (Keyboard.current.dKey.isPressed ||
                Keyboard.current.rightArrowKey.isPressed)
                movimento = 1f;

            // Pulo
            if (Keyboard.current.spaceKey.wasPressedThisFrame)
                Pular();
        }

        VerificarChao();
        VirarPlayer();
    }

    private void FixedUpdate()
    {
        if (!controleLocal)
            return;
        // Movimento com inércia
        float velocidadeAlvo = movimento * velocidade;

        float novaVelocidadeX = Mathf.MoveTowards(
            rb.linearVelocity.x,
            velocidadeAlvo,
            (movimento != 0 ? 1000f : desaceleracao) * Time.fixedDeltaTime
        );

        rb.linearVelocity = new Vector2(
            novaVelocidadeX,
            rb.linearVelocity.y
        );

        if(movimento != 0)
        {
            anim.SetBool("isWalking", true);
        }
        else
        {
            anim.SetBool("isWalking", false);
        }
    }

    public void DefinirControleLocal(bool ativo)
    {
        controleLocal = ativo;

        if (!ativo)
        {
            if (anim != null)
                anim.SetBool("isWalking", false);
                
            movimento = 0f;
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        }
    }

    private void VerificarChao()
    {
        estaNoChao = Physics2D.OverlapCircle(
            groundCheck.position,
            raioGroundCheck,
            groundLayer
        );

        if (estaNoChao)
            pulosRestantes = 1;
    }

    private void Pular()
    {
        if (pulosRestantes <= 0)
            return;

        rb.linearVelocity = new Vector2(
            rb.linearVelocity.x,
            forcaPulo
        );

        pulosRestantes--;
    }

    private void VirarPlayer()
    {
        if (movimento > 0)
            transform.localScale = new Vector3(1, 1, 1);

        else if (movimento < 0)
            transform.localScale = new Vector3(-1, 1, 1);
    }

    private void OnDrawGizmosSelected()
    {
        if (groundCheck == null)
            return;

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(
            groundCheck.position,
            raioGroundCheck
        );
    }
}

