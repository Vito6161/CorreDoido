using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : MonoBehaviour
{
    [Header("Movimentação")]
    [SerializeField] private float velocidade = 5f;
    [SerializeField] private float forcaPulo = 10f;

    private Rigidbody2D rb;
    private float movimento;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    private void Update()
    {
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

        VirarPlayer();
    }

    private void FixedUpdate()
    {
        rb.linearVelocity = new Vector2(
            movimento * velocidade,
            rb.linearVelocity.y
        );
    }

    private void Pular()
    {
        rb.linearVelocity = new Vector2(
            rb.linearVelocity.x,
            forcaPulo
        );
    }

    private void VirarPlayer()
    {
        if (movimento > 0)
            transform.localScale = new Vector3(1, 1, 1);

        else if (movimento < 0)
            transform.localScale = new Vector3(-1, 1, 1);
    }
}
