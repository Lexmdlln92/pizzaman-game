using UnityEngine;
using System.Collections;

[RequireComponent(typeof(Rigidbody2D))]
public class FollowPlayerFloor : MonoBehaviour
{
    // =========================================================
    // DETECCIÓN DEL PLAYER
    // =========================================================

    [Header("Detección del jugador")]
    [SerializeField] private float searchRadius = 4f;
    [SerializeField] private LayerMask playerLayer;

    // =========================================================
    // MOVIMIENTO
    // =========================================================

    [Header("Movimiento")]
    [SerializeField] private float velocityMovement = 2f;
    [SerializeField] private float maximumDistance = 8f;

    // =========================================================
    // BORDE
    // =========================================================

    [Header("Detección del borde")]
    [SerializeField] private LayerMask platformLayer;
    [SerializeField] private float edgeCheckDistance = 0.35f;
    [SerializeField] private float edgeCheckHeight = 0.5f;
    [SerializeField] private float edgeRayDistance = 1.5f;

    // =========================================================
    // ANIMACIÓN
    // =========================================================

    [Header("Animación")]
    [SerializeField] private Animator animator;

    [SerializeField] private string walkingParameter = "Walking";
    [SerializeField] private string deathTrigger = "DeathAlien";
    [SerializeField] private string hitTrigger = "HitAlien";

    // =========================================================
    // SPRITE
    // =========================================================

    [Header("Sprite")]
    [SerializeField] private SpriteRenderer spriteRenderer;

    [Tooltip("Actívalo si el sprite original mira hacia la derecha.")]
    [SerializeField] private bool spriteFacesRight = true;

    // =========================================================
    // AUDIO
    // =========================================================

    [Header("Audio")]
    [Tooltip("Sonido que se reproduce en loop mientras el Alien camina.")]
    [SerializeField] private AudioClip walkClip;
    [SerializeField, Range(0f, 1f)] private float walkVolume = 1f;
    [SerializeField, Range(0.1f, 3f)] private float walkPitch = 1f;

    // AudioSource propio del Alien (no usa AudioManager porque puede
    // haber varias instancias de Alien caminando al mismo tiempo).
    private AudioSource audioSource;

    // =========================================================
    // COMBATE
    // =========================================================

    [Header("Combate")]
    [SerializeField] private int hitsToDie = 3;

    [SerializeField] private float bodyDamageCooldown = 0.6f;

    [SerializeField] private float headHeightTolerance = 0.25f;

    [SerializeField] private float headHorizontalTolerance = 0.8f;

    [Tooltip("Tiempo tras un pisotón exitoso durante el cual se ignora el daño de cuerpo, para no confundir el rebote hacia arriba con un golpe de cuerpo.")]
    [SerializeField] private float headBounceProtection = 0.3f;

    // =========================================================
    // MUERTE
    // =========================================================

    [Header("Muerte")]
    [SerializeField] private float destroyAfterDeath = 2f;

    [Tooltip("Distancia hacia abajo para buscar el piso al morir.")]
    [SerializeField] private float groundSnapRayDistance = 3f;

    [Tooltip("Ajuste fino en Y si el sprite queda muy arriba/abajo del piso tras el snap.")]
    [SerializeField] private float groundSnapOffset = 0f;

    // =========================================================
    // VARIABLES
    // =========================================================

    private Transform playerTransform;

    private Vector3 initialPosition;

    private Rigidbody2D rb;

    private StatesMovement stateMovement;

    private int currentHeadHits;

    private float bodyDamageTimer;

    private float headBounceTimer;

    private bool isDead;

    public enum StatesMovement
    {
        Idle,
        FollowPlayer,
        WaitingAtEdge,
        GoBackToStartPosition
    }

    // =========================================================
    // START
    // =========================================================

    private void Start()
    {
        initialPosition = transform.position;

        stateMovement =
            StatesMovement.Idle;

        rb = GetComponent<Rigidbody2D>();

        if (animator == null)
        {
            animator =
                GetComponent<Animator>();
        }

        if (spriteRenderer == null)
        {
            spriteRenderer =
                GetComponent<SpriteRenderer>();
        }

        // -----------------------------------------------------
        // AUDIO SOURCE DEL WALK
        // -----------------------------------------------------

        audioSource =
            GetComponent<AudioSource>();

        if (audioSource == null)
        {
            audioSource =
                gameObject.AddComponent<AudioSource>();
        }

        audioSource.loop = true;
        audioSource.playOnAwake = false;
        audioSource.clip = walkClip;
        audioSource.volume = walkVolume;
        audioSource.pitch = walkPitch;

        SetWalking(false);

        currentHeadHits = 0;
        bodyDamageTimer = 0f;
    }

    // =========================================================
    // UPDATE
    // =========================================================

    private void Update()
    {
        if (isDead)
            return;

        if (bodyDamageTimer > 0f)
        {
            bodyDamageTimer -=
                Time.deltaTime;
        }

        if (headBounceTimer > 0f)
        {
            headBounceTimer -=
                Time.deltaTime;
        }

        switch (stateMovement)
        {
            case StatesMovement.Idle:
                WaitingState();
                break;

            case StatesMovement.FollowPlayer:
                FollowPlayerState();
                break;

            case StatesMovement.WaitingAtEdge:
                WaitingAtEdgeState();
                break;

            case StatesMovement.GoBackToStartPosition:
                GoBackToStartPositionState();
                break;
        }
    }

    // =========================================================
    // IDLE
    // =========================================================

    private void WaitingState()
    {
        SetWalking(false);

        Collider2D playerCollider =
            Physics2D.OverlapCircle(
                transform.position,
                searchRadius,
                playerLayer
            );

        if (playerCollider != null)
        {
            Player player =
                playerCollider
                    .GetComponentInParent<Player>();

            if (player != null)
            {
                playerTransform =
                    player.transform;

                stateMovement =
                    StatesMovement.FollowPlayer;

                SetWalking(true);
            }
        }
    }

    // =========================================================
    // SEGUIR PLAYER
    // =========================================================

    private void FollowPlayerState()
    {
        if (playerTransform == null)
        {
            stateMovement =
                StatesMovement.Idle;

            SetWalking(false);

            return;
        }

        // SIEMPRE MIRAR AL PLAYER
        LookAtPlayer();

        float horizontalDistance =
            Mathf.Abs(
                playerTransform.position.x -
                transform.position.x
            );

        if (horizontalDistance < 0.05f)
        {
            SetWalking(false);
            return;
        }

        float distanceToPlayer =
            Vector2.Distance(
                transform.position,
                playerTransform.position
            );

        if (
            distanceToPlayer >
            maximumDistance
        )
        {
            SetWalking(false);
            return;
        }

        float direction =
            Mathf.Sign(
                playerTransform.position.x -
                transform.position.x
            );

        // =====================================================
        // BORDE
        // =====================================================

        if (!CanMoveInDirection(direction))
        {
            stateMovement =
                StatesMovement.WaitingAtEdge;

            SetWalking(false);

            return;
        }

        // =====================================================
        // MOVIMIENTO
        // =====================================================

        transform.position +=
            Vector3.right *
            direction *
            velocityMovement *
            Time.deltaTime;

        SetWalking(true);
    }

    // =========================================================
    // ESPERAR EN BORDE
    // =========================================================

    private void WaitingAtEdgeState()
    {
        SetWalking(false);

        if (playerTransform == null)
        {
            stateMovement =
                StatesMovement.Idle;

            return;
        }

        // IMPORTANTE:
        // Aunque esté quieto, sigue mirando al Player.
        LookAtPlayer();

        float direction =
            Mathf.Sign(
                playerTransform.position.x -
                transform.position.x
            );

        float horizontalDistance =
            Mathf.Abs(
                playerTransform.position.x -
                transform.position.x
            );

        if (
            horizontalDistance > 0.05f &&
            CanMoveInDirection(direction)
        )
        {
            stateMovement =
                StatesMovement.FollowPlayer;

            SetWalking(true);
        }
    }

    // =========================================================
    // REGRESAR
    // =========================================================

    private void GoBackToStartPositionState()
    {
        if (isDead)
            return;

        SetWalking(true);

        LookAtPosition(
            initialPosition.x
        );

        float direction =
            Mathf.Sign(
                initialPosition.x -
                transform.position.x
            );

        if (!CanMoveInDirection(direction))
        {
            SetWalking(false);
            return;
        }

        transform.position =
            Vector2.MoveTowards(
                transform.position,
                initialPosition,
                velocityMovement *
                Time.deltaTime
            );

        if (
            Vector2.Distance(
                transform.position,
                initialPosition
            ) < 0.05f
        )
        {
            transform.position =
                initialPosition;

            playerTransform = null;

            stateMovement =
                StatesMovement.Idle;

            SetWalking(false);
        }
    }

    // =========================================================
    // MIRAR PLAYER
    // =========================================================

    private void LookAtPlayer()
    {
        if (playerTransform == null)
            return;

        LookAtPosition(
            playerTransform.position.x
        );
    }

    private void LookAtPosition(
        float targetX
    )
    {
        if (spriteRenderer == null)
            return;

        bool playerIsRight =
            targetX >
            transform.position.x;

        if (spriteFacesRight)
        {
            spriteRenderer.flipX =
                !playerIsRight;
        }
        else
        {
            spriteRenderer.flipX =
                playerIsRight;
        }
    }

    // =========================================================
    // BORDE
    // =========================================================

    private bool CanMoveInDirection(
        float direction
    )
    {
        Vector2 rayOrigin =
            new Vector2(
                transform.position.x +
                direction *
                edgeCheckDistance,

                transform.position.y +
                edgeCheckHeight
            );

        RaycastHit2D hit =
            Physics2D.Raycast(
                rayOrigin,
                Vector2.down,
                edgeRayDistance,
                platformLayer
            );

        return hit.collider != null;
    }

    // =========================================================
    // COLISIÓN CON PLAYER
    // =========================================================

    private void OnCollisionEnter2D(
        Collision2D collision
    )
    {
        if (isDead)
            return;

        Player player =
            collision.gameObject
                .GetComponentInParent<Player>();

        if (player == null)
            return;

        // =====================================================
        // ¿EL PLAYER CAYÓ SOBRE LA CABEZA?
        // =====================================================

        if (IsPlayerOnHead(player, collision))
        {
            PlayerLandedOnHead(player);

            return;
        }

        // =====================================================
        // SI NO ES CABEZA, ES CUERPO/BRAZOS
        // =====================================================

        DamagePlayer(player);
    }

    private void OnCollisionStay2D(
        Collision2D collision
    )
    {
        if (isDead)
            return;

        // Si acabamos de recibir un pisotón válido, ignoramos
        // el daño de cuerpo por un instante: el Player ya va
        // subiendo por el rebote y IsPlayerOnHead() dejaría de
        // reconocerlo como pisotón (revisa que esté cayendo),
        // lo que lo trataría erróneamente como golpe de cuerpo.
        if (headBounceTimer > 0f)
            return;

        Player player =
            collision.gameObject
                .GetComponentInParent<Player>();

        if (player == null)
            return;

        // No repetimos el conteo de pisotones en la cabeza aquí
        // (eso mataría al Alien en un solo frame si quedan
        // pegados). Si NO es la cabeza, seguimos aplicando daño
        // + knockback mientras el contacto continúe, para
        // separarlos de verdad en vez de dejarlos solapados.
        if (IsPlayerOnHead(player, collision))
            return;

        DamagePlayer(player);
    }

    // =========================================================
    // DETECTAR PISOTÓN
    // =========================================================

    private bool IsPlayerOnHead(
        Player player,
        Collision2D collision
    )
    {
        if (player == null)
            return false;

        // El Player debe estar físicamente por encima
        // del Alien.
        float playerBottom =
            player.transform.position.y;

        float alienTop =
            transform.position.y +
            headHeightTolerance;

        if (playerBottom < alienTop)
            return false;

        // Comprobamos que el contacto esté cerca
        // del centro horizontal de la cabeza.
        float horizontalDistance =
            Mathf.Abs(
                player.transform.position.x -
                transform.position.x
            );

        if (
            horizontalDistance >
            headHorizontalTolerance
        )
        {
            return false;
        }

        // Comprobamos que el Player esté cayendo.
        Rigidbody2D playerRb =
            player.GetComponent<Rigidbody2D>();

        if (playerRb != null)
        {
            if (playerRb.linearVelocity.y > 1f)
                return false;
        }

        // Finalmente buscamos un contacto superior.
        for (
            int i = 0;
            i < collision.contactCount;
            i++
        )
        {
            ContactPoint2D contact =
                collision.GetContact(i);

            if (
                Mathf.Abs(
                    contact.point.x -
                    transform.position.x
                ) <= headHorizontalTolerance
            )
            {
                return true;
            }
        }

        return false;
    }

    // =========================================================
    // PLAYER PISÓ LA CABEZA
    // =========================================================

    private void PlayerLandedOnHead(
        Player player
    )
    {
        if (isDead)
            return;

        Debug.Log(
            "El Player cayó sobre la cabeza del Alien."
        );

        // Rebote del Player.
        player.BounceFromAlien();

        // Ventana de gracia: evita que el frame siguiente,
        // con el Player ya subiendo por el rebote, se
        // confunda con un golpe de cuerpo en OnCollisionStay2D.
        headBounceTimer =
            headBounceProtection;

        // Cuenta el golpe.
        currentHeadHits++;

        Debug.Log(
            "Golpes al Alien: " +
            currentHeadHits +
            "/" +
            hitsToDie
        );

        if (
            currentHeadHits >=
            hitsToDie
        )
        {
            Die();
        }
        else
        {
            // Solo reproducimos la animación de golpe
            // si el Alien sigue vivo tras este impacto,
            // para no pisar la animación de muerte.
            PlayHitAnimation();
        }
    }

    // =========================================================
    // ANIMACIÓN DE GOLPE (sin morir)
    // =========================================================

    private void PlayHitAnimation()
    {
        if (isDead)
            return;

        if (animator != null)
        {
            animator.ResetTrigger(
                hitTrigger
            );

            animator.SetTrigger(
                hitTrigger
            );
        }

        // Sonido del golpe (usa el AudioManager, igual que
        // el resto de efectos del juego).
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayHitAlien();
        }
    }

    // =========================================================
    // DAÑO AL PLAYER
    // =========================================================

    private void DamagePlayer(
        Player player
    )
    {
        if (
            isDead ||
            player == null
        )
        {
            return;
        }

        if (bodyDamageTimer > 0f)
            return;

        bodyDamageTimer =
            bodyDamageCooldown;

        // El cuerpo y brazos hacen 1 de daño.
        player.RecibirDaño(1);

        Debug.Log(
            "El Alien golpeó al Player."
        );
    }

    // =========================================================
    // MUERTE DEL ALIEN
    // =========================================================

    private void Die()
    {
        if (isDead)
            return;

        isDead = true;

        Debug.Log(
            "El Alien recibió 3 golpes y murió."
        );

        // Detener lógica de movimiento.
        stateMovement =
            StatesMovement.Idle;

        SetWalking(false);

        // Detener sonido de caminata por si quedó sonando.
        if (audioSource != null && audioSource.isPlaying)
        {
            audioSource.Stop();
        }

        // Alinear al Alien con el piso antes de reproducir
        // la animación de muerte, para evitar que se vea
        // "flotando" sobre el tilemap.
        SnapToGround();

        // Detener física.
        if (rb != null)
        {
            rb.linearVelocity =
                Vector2.zero;

            rb.bodyType =
                RigidbodyType2D.Kinematic;
        }

        // Desactivar colliders.
        Collider2D[] colliders =
            GetComponentsInChildren<Collider2D>();

        foreach (
            Collider2D col in colliders
        )
        {
            col.enabled = false;
        }

        // Animación DeathAlien.
        if (animator != null)
        {
            animator.ResetTrigger(
                deathTrigger
            );

            animator.SetTrigger(
                deathTrigger
            );
        }
        else
        {
            Debug.LogWarning(
                "El Alien no tiene Animator asignado.",
                this
            );
        }

        // Sonido de muerte.
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayDeathAlien();
        }

        // Esperar 2 segundos y desaparecer.
        StartCoroutine(
            DestroyAfterDeath()
        );
    }

    // =========================================================
    // ALINEAR AL PISO (evita el efecto "flotando")
    // =========================================================

    private void SnapToGround()
    {
        RaycastHit2D hit =
            Physics2D.Raycast(
                transform.position,
                Vector2.down,
                groundSnapRayDistance,
                platformLayer
            );

        if (hit.collider != null)
        {
            Vector3 newPosition =
                transform.position;

            newPosition.y =
                hit.point.y +
                groundSnapOffset;

            transform.position =
                newPosition;
        }
    }

    // =========================================================
    // DESTRUIR ALIEN
    // =========================================================

    private IEnumerator DestroyAfterDeath()
    {
        yield return new WaitForSeconds(
            destroyAfterDeath
        );

        Destroy(gameObject);
    }

    // =========================================================
    // ANIMACIÓN WALK + SONIDO WALK
    // =========================================================

    private void SetWalking(
        bool walking
    )
    {
        if (animator != null)
        {
            animator.SetBool(
                walkingParameter,
                walking
            );
        }

        // -----------------------------------------------------
        // SONIDO DE CAMINATA
        // -----------------------------------------------------

        if (audioSource != null && walkClip != null)
        {
            if (walking)
            {
                if (!audioSource.isPlaying)
                {
                    audioSource.Play();
                }
            }
            else
            {
                if (audioSource.isPlaying)
                {
                    audioSource.Stop();
                }
            }
        }
    }

    // =========================================================
    // GIZMOS
    // =========================================================

    private void OnDrawGizmos()
    {
        // Radio de detección.
        Gizmos.color =
            Color.yellow;

        Gizmos.DrawWireSphere(
            transform.position,
            searchRadius
        );

        // Distancia máxima.
        Gizmos.color =
            Color.red;

        Gizmos.DrawWireSphere(
            transform.position,
            maximumDistance
        );

        // Raycast derecha.
        Gizmos.color =
            Color.cyan;

        Vector3 rightOrigin =
            new Vector3(
                transform.position.x +
                edgeCheckDistance,

                transform.position.y +
                edgeCheckHeight,

                transform.position.z
            );

        Gizmos.DrawLine(
            rightOrigin,
            rightOrigin +
            Vector3.down *
            edgeRayDistance
        );

        // Raycast izquierda.
        Vector3 leftOrigin =
            new Vector3(
                transform.position.x -
                edgeCheckDistance,

                transform.position.y +
                edgeCheckHeight,

                transform.position.z
            );

        Gizmos.DrawLine(
            leftOrigin,
            leftOrigin +
            Vector3.down *
            edgeRayDistance
        );

        // Área aproximada de la cabeza.
        Gizmos.color =
            Color.magenta;

        Vector3 headCenter =
            transform.position +
            Vector3.up *
            headHeightTolerance;

        Gizmos.DrawWireCube(
            headCenter,
            new Vector3(
                headHorizontalTolerance * 2f,
                headHeightTolerance,
                0.1f
            )
        );

        // Rayo de snap al piso al morir.
        Gizmos.color =
            Color.green;

        Gizmos.DrawLine(
            transform.position,
            transform.position +
            Vector3.down *
            groundSnapRayDistance
        );
    }
}