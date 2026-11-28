using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(CapsuleCollider))]
[RequireComponent(typeof(Animator))]
public class PlayerMovement : MonoBehaviour
{
    private static readonly int MoveX = Animator.StringToHash("MoveX");
    private static readonly int MoveZ = Animator.StringToHash("MoveZ");
    private static readonly int Speed = Animator.StringToHash("Speed");

    [Header("Movement")]
    [SerializeField] private float walkSpeed = 3f;
    [SerializeField] private float runSpeed = 6f;
    [SerializeField] private float rotationSpeed = 10f;
    private Vector3 moveDirection;

    [Header("Ground Movement")]
    [SerializeField] private LayerMask groundLayers = 1 << 3;
    [SerializeField, Min(0f)] private float groundSnapDistance = .8f;
    [SerializeField, Range(0f, 89f)] private float maxGroundSlope = 55f;
    [SerializeField, Min(0f)] private float groundStickSpeed = 2f;
    private CapsuleCollider capsule;

    [Header("References")]
    [SerializeField] private Transform cameraTransform;

    public Rigidbody rb;
    public Animator animator;
    public bool isBlocked = false;
    private PlayerAnimationController actionAnimations;


    private Vector2 input;

    private bool isRunning;

    public float currentSpeed;
    public bool IsMoving =>
        !ActionPlaying && input.sqrMagnitude > 0.01f;

    private bool ActionPlaying => actionAnimations != null && actionAnimations.IsActionPlaying;


    #region Unity Methods

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        capsule = GetComponent<CapsuleCollider>();
        rb.constraints &= ~RigidbodyConstraints.FreezePositionY;
        animator = GetComponent<Animator>();
        actionAnimations = GetComponent<PlayerAnimationController>();
    }

    private void Update()
    {
        ReadInput();
        UpdateAnimator();
    }

    private void FixedUpdate()
    {
        Move();
        RotatePlayer();
    }


    #endregion

    #region Functions

    private void ReadInput()
    {
        if (InventoryUI.IsInputBlocked)
        {
            input = Vector2.zero;
            isRunning = false;
            return;
        }
        input.x = Input.GetAxisRaw("Horizontal");
        input.y = Input.GetAxisRaw("Vertical");

        input = Vector2.ClampMagnitude(input, 1f);

        isRunning = Input.GetKey(KeyCode.LeftShift);
    }
    private void Move()
    {
        if (ActionPlaying)
        {
            StopForAction();
            return;
        }
        if(isBlocked) return;
        currentSpeed = isRunning ? runSpeed : walkSpeed;

        Vector3 forward = cameraTransform.forward;
        Vector3 right = cameraTransform.right;

        forward.y = 0f;
        right.y = 0f;

        forward.Normalize();
        right.Normalize();

        moveDirection = forward * input.y + right * input.x;

        if (moveDirection.sqrMagnitude > 1f)
            moveDirection.Normalize();

        Vector3 playerMovement =
            moveDirection * currentSpeed;

        Vector3 velocity = rb.linearVelocity;
        velocity.x = playerMovement.x;
        velocity.z = playerMovement.z;

        if (TryGetGround(out RaycastHit ground, out float gap))
        {
            Vector3 alongGround = Vector3.ProjectOnPlane(playerMovement, ground.normal);
            if (alongGround.sqrMagnitude > .0001f)
                alongGround = alongGround.normalized * playerMovement.magnitude;

            velocity.x = alongGround.x;
            velocity.z = alongGround.z;
            velocity.y = alongGround.y - groundStickSpeed;
            if (gap > 0f)
                velocity.y = Mathf.Min(velocity.y, -gap / Time.fixedDeltaTime);
        }

        rb.linearVelocity = velocity;
    }

    private bool TryGetGround(out RaycastHit hit, out float gap)
    {
        Bounds bounds = capsule.bounds;
        float radius = Mathf.Min(bounds.extents.x, bounds.extents.z) * .95f;
        const float probeLift = .1f;
        Vector3 origin = new Vector3(bounds.center.x, bounds.min.y + radius + probeLift, bounds.center.z);
        bool found = Physics.SphereCast(origin, radius, Vector3.down, out hit,
            probeLift + groundSnapDistance, groundLayers, QueryTriggerInteraction.Ignore);
        gap = found ? hit.distance - probeLift : 0f;
        return found && hit.normal.y >= Mathf.Cos(maxGroundSlope * Mathf.Deg2Rad);
    }

    internal void StopForAction()
    {
        moveDirection = Vector3.zero;
        currentSpeed = 0f;
        if (rb != null)
        {
            Vector3 velocity = rb.linearVelocity;
            if (capsule != null && TryGetGround(out _, out _))
                velocity.y = -groundStickSpeed;
            rb.linearVelocity = new Vector3(0f, velocity.y, 0f);
        }
    }

    private void RotatePlayer()
    {
        if (moveDirection.sqrMagnitude < 0.001f)
            return;

        Quaternion targetRotation = Quaternion.LookRotation(moveDirection);

        rb.MoveRotation(
            Quaternion.Slerp(
                rb.rotation,
                targetRotation,
                rotationSpeed * Time.fixedDeltaTime));
    }
    private void UpdateAnimator()
    {
        if (ActionPlaying)
        {
            animator.SetFloat(MoveX, 0f);
            animator.SetFloat(MoveZ, 0f);
            animator.SetFloat(Speed, 0f);
            return;
        }
        if (isBlocked) return;
        Vector3 localMove =
            transform.InverseTransformDirection(
                moveDirection * currentSpeed
            );

        float inputMagnitude = input.magnitude;

        animator.SetFloat(
            MoveX,
            Mathf.Clamp(localMove.x / runSpeed, -1f, 1f),
            0.1f,
            Time.deltaTime
        );

        animator.SetFloat(
            MoveZ,
            Mathf.Clamp(localMove.z / runSpeed, -1f, 1f),
            0.1f,
            Time.deltaTime
        );

        float animationSpeed = 0f;

        if (inputMagnitude > 0.01f)
            animationSpeed = isRunning ? 1f : 0.5f;

        animator.SetFloat(
            Speed,
            animationSpeed,
            0.1f,
            Time.deltaTime
        );
    }




    #endregion




}
