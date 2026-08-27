using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(CapsuleCollider2D))]
public class Player : MonoBehaviour
{
    // ---------- Movimiento principal ----------
    [Header("Movimiento")]
    [SerializeField] private float moveSpeed = 6f;
    [SerializeField] private float jumpForce = 12f;
    [SerializeField] private float boxBounceForce = 4f;

    // ---------- Rebote del Alien ----------
    [Header("Rebote del Alien")]
    [SerializeField] private float alienBounceForce = 12f;

    // ---------- Detección del suelo ----------
    [Header("Suelo")]
    [SerializeField] private Transform groundCheck;
    [SerializeField] private float groundCheckRadius = 0.2f;
    [SerializeField] private LayerMask groundLayer;

    // ---------- Animación ----------
    [Header("Animación")]
    [SerializeField] private Animator animator;
    [SerializeField] private string speedParameterName = "Speed";
    [SerializeField] private string verticalVelocityParameterName = "VerticalVelocity";
    [SerializeField] private string isGroundedParameterName = "IsGrounded";
    [SerializeField] private string deathTriggerName = "Morir";
    [SerializeField] private string hitTriggerName = "HitPizzaman";

    private int speedParameterHash = -1;
    private int verticalVelocityParameterHash = -1;
    private int isGroundedParameterHash = -1;

    private bool hasSpeedParameter;
    private bool hasVerticalVelocityParameter;
    private bool hasIsGroundedParameter;

    // ---------- Sensación de salto ----------
    [Header("Jump Feel")]
    [SerializeField] private float coyoteTime = 0.12f;
    [SerializeField] private float jumpBufferTime = 0.12f;

    // ---------- Daño ----------
    [Header("Daño y Knockback")]
    [SerializeField] private string trapTag = "Tramp";
    [SerializeField] private string deadFloorTag = "DeadFloor";

    [SerializeField] private float knockbackForceX = 7f;
    [SerializeField] private float knockbackForceY = 5f;
    [SerializeField] private float knockbackDuration = 0.2f;
    [SerializeField] private float invulnerabilityDuration = 0.5f;

    [SerializeField] private float deathAnimationFallbackDuration = 1f;

    // ---------- Game Over ----------
    [Header("Game Over")]
    [Tooltip("Referencia al script que controla el panel de Game Over (Retry/Exit).")]
    [SerializeField] private MenuGameOver menuGameOver;

    private float invulnerabilityTimer;
    private float knockbackTimer;

    private Rigidbody2D rb;
    private float horizontalInput;
    private Keyboard keyboard;

    private float coyoteTimer;
    private float jumpBufferTimer;
    private bool jumpRequest;
    private bool isRestarting;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();

        rb.freezeRotation = true;

        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }

        if (animator != null)
        {
            hasSpeedParameter =
                HasAnimatorParameter(animator, speedParameterName);

            hasVerticalVelocityParameter =
                HasAnimatorParameter(
                    animator,
                    verticalVelocityParameterName
                );

            hasIsGroundedParameter =
                HasAnimatorParameter(
                    animator,
                    isGroundedParameterName
                );

            if (hasSpeedParameter)
                speedParameterHash =
                    Animator.StringToHash(speedParameterName);

            if (hasVerticalVelocityParameter)
                verticalVelocityParameterHash =
                    Animator.StringToHash(
                        verticalVelocityParameterName
                    );

            if (hasIsGroundedParameter)
                isGroundedParameterHash =
                    Animator.StringToHash(
                        isGroundedParameterName
                    );

            if (!HasAnimatorParameter(animator, deathTriggerName))
            {
                Debug.LogWarning(
                    $"[{nameof(Player)}] El Trigger '{deathTriggerName}' no existe en el Animator.",
                    this
                );
            }

            if (!HasAnimatorParameter(animator, hitTriggerName))
            {
                Debug.LogWarning(
                    $"[{nameof(Player)}] El Trigger '{hitTriggerName}' no existe en el Animator.",
                    this
                );
            }
        }

        if (menuGameOver == null)
        {
            Debug.LogWarning(
                $"[{nameof(Player)}] 'Menu Game Over' no está asignado en el Inspector.",
                this
            );
        }
    }

    private void Update()
    {
        if (isRestarting)
            return;

        keyboard = Keyboard.current;

        if (keyboard == null)
            return;

        if (invulnerabilityTimer > 0f)
            invulnerabilityTimer -= Time.deltaTime;

        if (knockbackTimer > 0f)
            knockbackTimer -= Time.deltaTime;

        horizontalInput = 0f;

        if (knockbackTimer <= 0f)
        {
            if (
                keyboard.aKey.isPressed ||
                keyboard.leftArrowKey.isPressed
            )
            {
                horizontalInput = -1f;
            }
            else if (
                keyboard.dKey.isPressed ||
                keyboard.rightArrowKey.isPressed
            )
            {
                horizontalInput = 1f;
            }

            if (horizontalInput != 0f)
            {
                Vector3 scale = transform.localScale;

                scale.x =
                    Mathf.Abs(scale.x) *
                    Mathf.Sign(horizontalInput);

                transform.localScale = scale;
            }
        }

        // =====================================================
        // ANIMACIÓN
        // =====================================================

        if (animator != null)
        {
            if (hasSpeedParameter)
            {
                animator.SetFloat(
                    speedParameterHash,
                    Mathf.Abs(horizontalInput)
                );
            }

            if (hasVerticalVelocityParameter)
            {
                animator.SetFloat(
                    verticalVelocityParameterHash,
                    rb.linearVelocity.y
                );
            }

            if (hasIsGroundedParameter)
            {
                animator.SetBool(
                    isGroundedParameterHash,
                    IsGrounded()
                );
            }
        }

        // =====================================================
        // COYOTE TIME
        // =====================================================

        if (IsGrounded())
            coyoteTimer = coyoteTime;
        else
            coyoteTimer -= Time.deltaTime;

        // =====================================================
        // JUMP BUFFER
        // =====================================================

        if (
            keyboard.spaceKey.wasPressedThisFrame ||
            keyboard.wKey.wasPressedThisFrame ||
            keyboard.upArrowKey.wasPressedThisFrame
        )
        {
            jumpBufferTimer = jumpBufferTime;
        }
        else
        {
            jumpBufferTimer -= Time.deltaTime;
        }

        if (
            jumpBufferTimer > 0f &&
            coyoteTimer > 0f &&
            knockbackTimer <= 0f
        )
        {
            jumpRequest = true;

            jumpBufferTimer = 0f;
            coyoteTimer = 0f;
        }
    }

    private bool HasAnimatorParameter(
        Animator targetAnimator,
        string parameterName
    )
    {
        foreach (var parameter in targetAnimator.parameters)
        {
            if (parameter.name == parameterName)
                return true;
        }

        return false;
    }

    private void FixedUpdate()
    {
        if (isRestarting)
        {
            rb.linearVelocity =
                new Vector2(
                    0f,
                    rb.linearVelocity.y
                );

            return;
        }

        if (knockbackTimer <= 0f)
        {
            rb.linearVelocity =
                new Vector2(
                    horizontalInput * moveSpeed,
                    rb.linearVelocity.y
                );
        }

        if (jumpRequest)
        {
            rb.linearVelocity =
                new Vector2(
                    rb.linearVelocity.x,
                    jumpForce
                );

            jumpRequest = false;

            AudioManager.Instance?.PlayJump();
        }
    }

    // =========================================================
    // TRIGGER
    // =========================================================

    private void OnTriggerEnter2D(Collider2D other)
    {
        HandleHazardCollision(other);

        if (other.CompareTag("Coin"))
        {
            if (CoinManager.Instance != null)
            {
                CoinManager.Instance.AddCoin(1);

                AudioManager.Instance?.PlayCoin();
            }

            Destroy(other.gameObject);
        }
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        // Si el Player queda solapado con una trampa
        // (por ejemplo el knockback no alcanzó a sacarlo),
        // seguimos revisando el daño mientras dure el contacto.
        // RecibirDaño() ya respeta el cooldown de invulnerabilidad,
        // así que esto no duplica el daño en el mismo instante.
        HandleHazardCollision(other);
    }

    // =========================================================
    // COLISIÓN
    // =========================================================

    private void OnCollisionEnter2D(Collision2D collision)
    {
        HandleHazardCollision(collision.collider);

        GameObject box =
            FindBoxObject(collision.collider);

        if (
            box != null &&
            IsTopContact(collision)
        )
        {
            rb.linearVelocity =
                new Vector2(
                    rb.linearVelocity.x,
                    Mathf.Max(
                        rb.linearVelocity.y,
                        boxBounceForce
                    )
                );

            BreakBox(box);

            return;
        }
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        // Mismo motivo que OnTriggerStay2D: si el Player queda
        // atascado contra una trampa/piso con collider físico,
        // seguimos revisando el daño mientras dure el contacto.
        HandleHazardCollision(collision.collider);
    }

    // =========================================================
    // DAÑO
    // =========================================================

    private void HandleHazardCollision(Collider2D other)
    {
        if (isRestarting)
            return;

        if (
            other.CompareTag(deadFloorTag) ||
            other.gameObject.name
                .ToLower()
                .Contains("dead_floor")
        )
        {
            MorirInstantaneamente();
            return;
        }

        if (other.CompareTag(trapTag))
        {
            RecibirDaño(1);
        }
    }

    // IMPORTANTE:
    // Ahora es PUBLIC para que el Alien pueda llamarlo.
    public void RecibirDaño(int daño)
    {
        if (
            isRestarting ||
            invulnerabilityTimer > 0f
        )
        {
            return;
        }

        invulnerabilityTimer =
            invulnerabilityDuration;

        LivePlayer livePlayer =
            GetComponent<LivePlayer>();

        if (livePlayer != null)
        {
            livePlayer.TomarDaño(daño);
        }

        AplicarKnockback();

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayFall();
        }

        if (
            livePlayer != null &&
            livePlayer.GetVidaActual() <= 0
        )
        {
            TriggerDeathRestart();
        }
        else
        {
            // Solo reproducimos la animación de golpe
            // si el Player sigue vivo tras este daño,
            // para no pisar la animación de muerte.
            PlayHitAnimation();
        }
    }

    // =========================================================
    // ANIMACIÓN DE GOLPE (sin morir)
    // =========================================================

    private void PlayHitAnimation()
    {
        if (isRestarting)
            return;

        if (animator != null)
        {
            animator.ResetTrigger(
                hitTriggerName
            );

            animator.SetTrigger(
                hitTriggerName
            );
        }
    }

    // =========================================================
    // REBOTE SOBRE EL ALIEN
    // =========================================================

    public void BounceFromAlien()
    {
        if (isRestarting || rb == null)
            return;

        // Cancela el movimiento vertical actual
        // y fuerza el rebote.
        rb.linearVelocity =
            new Vector2(
                rb.linearVelocity.x,
                alienBounceForce
            );

        jumpRequest = false;
        coyoteTimer = 0f;
        jumpBufferTimer = 0f;

        AudioManager.Instance?.PlayJump();
    }

    // =========================================================
    // MUERTE INSTANTÁNEA
    // =========================================================

    private void MorirInstantaneamente()
    {
        if (isRestarting)
            return;

        LivePlayer livePlayer =
            GetComponent<LivePlayer>();

        if (livePlayer != null)
        {
            int vidaActual =
                livePlayer.GetVidaActual();

            if (vidaActual > 0)
            {
                livePlayer.TomarDaño(vidaActual);
            }
        }

        TriggerDeathRestart();
    }

    // =========================================================
    // KNOCKBACK
    // =========================================================

    private void AplicarKnockback()
    {
        if (rb == null)
            return;

        knockbackTimer =
            knockbackDuration;

        float direction =
            transform.localScale.x != 0
                ? -Mathf.Sign(transform.localScale.x)
                : -1f;

        // Empuje hacia arriba Y hacia el lado contrario,
        // para sacar al Player de encima de la trampa
        // en vez de dejarlo caer de nuevo sobre ella.
        rb.linearVelocity =
            new Vector2(
                0f,
                knockbackForceY
            );

        rb.AddForce(
            new Vector2(
                direction * knockbackForceX,
                0f
            ),
            ForceMode2D.Impulse
        );
    }

    // =========================================================
    // MUERTE DEL PLAYER
    // =========================================================

    private void TriggerDeathRestart()
    {
        if (isRestarting)
            return;

        isRestarting = true;

        Collider2D col =
            GetComponent<Collider2D>();

        if (col != null)
            col.enabled = false;

        if (rb != null)
        {
            rb.linearVelocity =
                Vector2.zero;

            rb.bodyType =
                RigidbodyType2D.Kinematic;
        }

        if (animator != null)
        {
            animator.ResetTrigger(
                deathTriggerName
            );

            animator.SetTrigger(
                deathTriggerName
            );
        }

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayFall();
        }

        float animationDuration =
            GetDeathAnimationDuration();

        // En vez de reiniciar automáticamente, esperamos a que
        // termine la animación de muerte y mostramos el panel
        // de Game Over (Retry / Exit).
        StartCoroutine(
            ShowGameOverAfterDelay(
                animationDuration
            )
        );
    }

    private float GetDeathAnimationDuration()
    {
        if (
            animator != null &&
            animator.runtimeAnimatorController != null
        )
        {
            foreach (
                var clip in
                animator.runtimeAnimatorController
                    .animationClips
            )
            {
                if (
                    clip != null &&
                    (
                        clip.name == "Death" ||
                        clip.name == "Player_Death"
                    )
                )
                {
                    return clip.length;
                }
            }
        }

        return deathAnimationFallbackDuration;
    }

    // =========================================================
    // BOX
    // =========================================================

    private GameObject FindBoxObject(
        Collider2D collider
    )
    {
        Transform current =
            collider.transform;

        while (current != null)
        {
            if (current.CompareTag("Box"))
                return GetBoxRoot(
                    current.gameObject
                );

            current = current.parent;
        }

        return null;
    }

    private GameObject GetBoxRoot(
        GameObject boxPart
    )
    {
        Rigidbody2D boxBody =
            boxPart.GetComponentInParent<Rigidbody2D>();

        return boxBody != null
            ? boxBody.gameObject
            : boxPart;
    }

    private void BreakBox(GameObject box)
    {
        Animator boxAnimator =
            box.GetComponentInChildren<Animator>();

        if (boxAnimator != null)
            boxAnimator.enabled = true;

        AudioManager.Instance?.PlayPizzaBoxExplosion();

        foreach (
            Collider2D boxCollider
            in box.GetComponentsInChildren<Collider2D>()
        )
        {
            boxCollider.enabled = false;
        }
    }

    // =========================================================
    // CONTACTO SUPERIOR
    // =========================================================

    private bool IsTopContact(
        Collision2D collision
    )
    {
        for (
            int contactIndex = 0;
            contactIndex < collision.contactCount;
            contactIndex++
        )
        {
            if (
                collision
                    .GetContact(contactIndex)
                    .normal.y > 0.5f
            )
            {
                return true;
            }
        }

        return false;
    }

    // =========================================================
    // GAME OVER
    // =========================================================

    private System.Collections.IEnumerator
        ShowGameOverAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);

        if (menuGameOver != null)
        {
            menuGameOver.ShowGameOver();
        }
        else
        {
            Debug.LogWarning(
                $"[{nameof(Player)}] No se pudo mostrar el Game Over: 'Menu Game Over' no está asignado.",
                this
            );

            // Fallback: si no hay panel asignado, reinicia
            // directamente para no dejar el juego bloqueado.
            SceneManager.LoadScene(
                SceneManager.GetActiveScene().name
            );
        }
    }

    // =========================================================
    // GROUND
    // =========================================================

    private bool IsGrounded()
    {
        Vector2 checkPos =
            groundCheck != null
                ? groundCheck.position
                : transform.position +
                  Vector3.down * 0.5f;

        return Physics2D.OverlapCircle(
            checkPos,
            groundCheckRadius,
            groundLayer
        );
    }

    // =========================================================
    // GIZMOS
    // =========================================================

    private void OnDrawGizmosSelected()
    {
        Vector2 checkPos =
            groundCheck != null
                ? groundCheck.position
                : transform.position +
                  Vector3.down * 0.5f;

        Gizmos.color = Color.green;

        Gizmos.DrawWireSphere(
            checkPos,
            groundCheckRadius
        );
    }
}