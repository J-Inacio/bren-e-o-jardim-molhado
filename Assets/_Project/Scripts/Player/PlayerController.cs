using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour
{
    static readonly int StateId = Animator.StringToHash("State");

    [Header("Movimento")]
    [SerializeField] float walkSpeed = 5.5f;
    [SerializeField] float climbSpeed = 3.5f;
    [SerializeField] float acceleration = 60f;
    [SerializeField] float jumpVelocity = 16.8f;
    [SerializeField] float gravityScale = 4.5f;
    [SerializeField] float fallMultiplier = 1.6f;
    [SerializeField] float maxFallSpeed = 25f;
    [SerializeField, Range(0f, 1f)] float jumpCutFactor = 0.5f;
    [SerializeField] float coyoteTime = 0.1f;
    [SerializeField] float jumpBuffer = 0.1f;
    [SerializeField] float climbLockTime = 0.25f;
    [Tooltip("Queda máxima, em blocos por segundo, com o guarda-chuva aberto (Espaço segurado na queda).")]
    [SerializeField] float glideFallSpeed = 2f;
    [Tooltip("Segundos de voo por salto, de uma vez só: soltar o Espaço no ar fecha até tocar o chão ou a escada.")]
    [SerializeField] float maxGlideTime = 1.5f;

    [Header("Detecção")]
    [SerializeField] Transform feet;
    [SerializeField] Vector2 feetSize = new Vector2(0.5f, 0.1f);
    [SerializeField] LayerMask groundMask;

    [Header("Visual")]
    [SerializeField] SpriteRenderer sprite;
    [Tooltip("Opcional. Sem arte ainda, pode ficar vazio.")]
    [SerializeField] Animator animator;

    Rigidbody2D rb;
    InputAction moveAction, jumpAction;
    JumpTimers timers;
    Vector2 input;
    float attackPose;
    bool jumpPressed, jumpReleased;   // Latched in Update and consumed in FixedUpdate, so no key press is lost.
    bool jumpHeld;
    bool walksAlone;   // The ending scene drives her, so the keyboard no longer does.
    bool grounded, climbing, gliding;
    float climbLock;
    float glideLeft;
    int ladders;

    public float SpeedMultiplier { get; set; } = 1f;
    public float JumpMultiplier { get; set; } = 1f;
    public PlayerState State { get; private set; }

    const float WalkStride = 1.4f, ClimbStride = 0.9f;
    readonly StepCounter steps = new StepCounter();

    const float FloatingTolerance = 0.5f;   // Slack to stay grounded on a swaying platform.
    const float LandSpeed = 4f;   // Anything lower is just a step and should not play the landing sound.
    float fallSpeed;
    public event System.Action Jumped, Landed, GlideOpened, Stepped;
    public bool FacingLeft => sprite.flipX;
    public bool Climbing => climbing;
    // The tutorial shows keys or buttons depending on this.
    public bool UsingGamepad { get; private set; }

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.sleepMode = RigidbodySleepMode2D.NeverSleep;   // While asleep she gets no OnTriggerStay2D: standing in water did not cost a life.
        if (feet == null || sprite == null || groundMask.value == 0)
        {
            Debug.LogError($"{name}: PlayerController precisa de 'feet', 'sprite' e 'groundMask'.", this);
            enabled = false;
            return;
        }

        timers = new JumpTimers(coyoteTime, jumpBuffer);
        glideLeft = maxGlideTime;

        moveAction = new InputAction("Move", InputActionType.Value);
        moveAction.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/upArrow")
            .With("Down", "<Keyboard>/downArrow")
            .With("Left", "<Keyboard>/leftArrow")
            .With("Right", "<Keyboard>/rightArrow");
        moveAction.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/w")
            .With("Down", "<Keyboard>/s")
            .With("Left", "<Keyboard>/a")
            .With("Right", "<Keyboard>/d");
        moveAction.AddBinding("<Gamepad>/leftStick");

        jumpAction = new InputAction("Jump", InputActionType.Button);
        jumpAction.AddBinding("<Keyboard>/space");
        jumpAction.AddBinding("<Gamepad>/buttonSouth");
    }

    void OnEnable()
    {
        moveAction.Enable();
        jumpAction.Enable();
    }

    void OnDisable()
    {
        moveAction.Disable();
        jumpAction.Disable();
        // Triggers do not report exit when the object is disabled.
        ladders = 0;
        climbing = false;
        gliding = false;
        glideLeft = maxGlideTime;
        attackPose = 0f;
        jumpPressed = jumpReleased = jumpHeld = false;
        input = Vector2.zero;
        timers.Reset();
    }

    void OnDestroy()
    {
        moveAction?.Dispose();
        jumpAction?.Dispose();
    }

    void Update()
    {
        if (Time.timeScale == 0f) return;

        if (!walksAlone)
        {
            input = moveAction.ReadValue<Vector2>();
            if (jumpAction.WasPressedThisFrame()) jumpPressed = true;
            if (jumpAction.WasReleasedThisFrame()) jumpReleased = true;
            jumpHeld = jumpAction.IsPressed();
            InputControl used = jumpAction.activeControl ?? moveAction.activeControl;
            if (used != null) UsingGamepad = used.device is Gamepad;
        }

        if (input.x != 0f) sprite.flipX = input.x < 0f;
        if (animator == null) return;
        animator.SetInteger(StateId, (int)State);
        animator.speed = climbing && input == Vector2.zero ? 0f : 1f;
    }

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        Vector2 v = rb.linearVelocity;

        bool wasGrounded = grounded;
        Collider2D floor = Physics2D.OverlapBox(feet.position, feetSize, 0f, groundMask);
        Rigidbody2D floorBody = floor != null ? floor.attachedRigidbody : null;
        bool floating = floorBody != null && floorBody.bodyType == RigidbodyType2D.Kinematic;
        float floorSpeed = floating ? floorBody.linearVelocity.y : 0f;
        grounded = floor != null && v.y <= floorSpeed + (floating ? FloatingTolerance : 0.01f);
        if (grounded && !wasGrounded && fallSpeed < -LandSpeed) Landed?.Invoke();
        fallSpeed = v.y;
        if (grounded && floating) v.y = floorSpeed;   // Without moving along, she could not jump while the lily pad rises.
        CountSteps(v, dt);   // Uses the speed left by physics: pushing against a wall makes no footsteps.

        timers.Tick(dt, grounded, jumpPressed);
        jumpPressed = false;

        climbLock -= dt;
        bool ladderNearby = ladders > 0;
        if (ladderNearby && climbLock <= 0f && Mathf.Abs(input.y) > 0.5f) climbing = true;
        if (!ladderNearby) climbing = false;

        float top = walkSpeed * SpeedMultiplier;
        v.x = PlayerMovementMath.Approach(v.x, input.x * top, acceleration * dt);
        if (climbing) v = new Vector2(input.x * walkSpeed * 0.5f, input.y * climbSpeed);

        if (jumpReleased && !climbing) v.y = PlayerMovementMath.CutJump(v.y, jumpCutFactor);
        jumpReleased = false;

        if (timers.TryConsume(climbing))
        {
            v.y = jumpVelocity * JumpMultiplier;
            Jumped?.Invoke();
            climbing = false;
            grounded = false;
            climbLock = climbLockTime;   // Keeps her from grabbing the ladder again right after jumping.
        }

        bool wasGliding = gliding;
        gliding = glideLeft > 0f && PlayerMovementMath.IsGliding(jumpHeld, grounded, climbing, v.y);
        glideLeft = PlayerMovementMath.GlideLeft(glideLeft, maxGlideTime, gliding, grounded, climbing, dt);
        if (gliding && !wasGliding) GlideOpened?.Invoke();
        v.y = PlayerMovementMath.ClampFall(v.y, gliding ? glideFallSpeed : maxFallSpeed);
        rb.gravityScale = PlayerMovementMath.GravityScale(v.y, climbing, gravityScale, fallMultiplier);
        rb.linearVelocity = v;
        attackPose = Mathf.Max(0f, attackPose - dt);
        State = PlayerMovementMath.PickState(climbing, grounded, v.x, v.y, gliding, attackPose > 0f);
    }

    void CountSteps(Vector2 v, float dt)
    {
        if (!climbing && !grounded) { steps.Reset(); return; }
        float moved = climbing ? Mathf.Abs(v.y) : Mathf.Abs(v.x);
        if (steps.Tick(moved * dt, climbing ? ClimbStride : WalkStride)) Stepped?.Invoke();
    }

    public void WalkAlone(float direction)
    {
        walksAlone = true;
        input = new Vector2(direction, 0f);
        jumpPressed = jumpReleased = jumpHeld = false;
    }

    public void ShowAttackPose(float seconds)
    {
        attackPose = seconds;
    }

    public void ResetMotion()
    {
        climbing = false;
        gliding = false;
        glideLeft = maxGlideTime;
        attackPose = 0f;
        jumpPressed = jumpReleased = jumpHeld = false;
        climbLock = 0f;
        fallSpeed = 0f;
        steps.Reset();
        timers.Reset();
        rb.linearVelocity = Vector2.zero;
    }

    public TrailSample MakeTrailSample(float dt)
    {
        Vector2 v = rb.linearVelocity;
        float effort = climbing ? v.magnitude / climbSpeed : Mathf.Abs(v.x) / walkSpeed;
        if (!climbing && !grounded) effort = Mathf.Max(effort, 0.5f) * JumpMultiplier;
        if (effort < 0.02f) effort = 0f;
        return new TrailSample
        {
            position = rb.position,
            facingLeft = sprite.flipX,
            animState = (int)State,
            cost = dt * effort
        };
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Ladder")) ladders++;
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Ladder")) ladders = Mathf.Max(0, ladders - 1);
    }
}
