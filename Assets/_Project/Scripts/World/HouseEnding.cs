using System;
using UnityEngine;
using UnityEngine.InputSystem;

// Nothing can hurt her from the lamp post on. Everything follows deltaTime so pausing freezes the scene.
public class HouseEnding : MonoBehaviour
{
    const float ContactX = -6f;
    const float PushX = -6.5f;
    const float FeetBelowRoot = 0.45f;
    const float InsideTrail = 0.22f;
    const float VillainSpeed = 5.5f, FleeSpeed = 8.8f, FallSpeed = 14f;
    const float DoorReach = 0.12f, LandedHeight = 0.12f;
    const float Step = 0.08f, IdleFps = 5.5f, RunFps = 12f;
    const float HitEnd = 0.32f, PushEnd = 1.2f, ThrownEnd = 1.52f, ScaredEnd = 1.92f;
    const float SlideSeconds = 0.12f, QuietSeconds = 0.9f;
    const int HitFrames = 8;

    enum Villain { Running, Hitting, Fleeing, Gone }

    [SerializeField] PlayerController player;
    [SerializeField] SpriteRenderer playerSprite;
    [Tooltip("A luz que acompanha a Bren: apaga quando a porta fecha.")]
    [SerializeField] Behaviour playerLight;
    [SerializeField] ShadowStalker stalker;
    [SerializeField] SpriteRenderer door, bubble, villain;
    [Tooltip("Quadros de 80 ms: ela de costas, a porta abrindo, ela entrando, a porta fechando.")]
    [SerializeField] Sprite[] doorFrames;
    [SerializeField] Sprite[] growFrames, idleFrames, hitFrames, releaseFrames, glowFrames;
    [Tooltip("Impacto, empurra 1 e 2, volta, susto 1 e 2.")]
    [SerializeField] Sprite[] villainFrames;
    [SerializeField] Sprite[] runFrames;
    [Tooltip("Bolinhas subindo e vaga-lumes; aparecem com a bolha fechada.")]
    [SerializeField] BubbleSparkles sparkles;

    InputAction skipAction;
    Camera cam;
    Villain state;
    bool playing, wasPaused, atDoor, doorClosed, bubbleOpen, followsTrail, holding, thrown;
    float time, doorTime, bubbleTime, stateTime, arrival, grow, hitFromX, villainX, villainY;

    public bool IsPlaying => playing;
    public bool BubbleClosed => bubbleOpen && bubbleTime >= grow;
    public bool VillainGone => state == Villain.Gone;
    public bool InsideHouse => doorClosed;

    public event Action Finished;

    float DoorX => transform.position.x;
    float GroundY => transform.position.y;

    void Awake()
    {
        if (player == null || playerSprite == null || playerLight == null || stalker == null || door == null || bubble == null || villain == null || sparkles == null
            || Empty(doorFrames) || Empty(growFrames) || Empty(idleFrames) || Empty(releaseFrames) || Empty(glowFrames) || Empty(runFrames)
            || hitFrames == null || hitFrames.Length != HitFrames + 2 || villainFrames == null || villainFrames.Length != 6)
        {
            Debug.LogError($"{name}: HouseEnding com referência vazia.", this);
            enabled = false;
            return;
        }
        door.enabled = bubble.enabled = villain.enabled = false;
        skipAction = new InputAction("Skip", InputActionType.Button);
        skipAction.AddBinding("<Keyboard>/enter");
        skipAction.AddBinding("<Keyboard>/numpadEnter");
        skipAction.AddBinding("<Gamepad>/buttonNorth");
    }

    static bool Empty(Sprite[] list) => list == null || list.Length == 0;

    void OnDisable() { skipAction?.Disable(); }
    void OnDestroy() { skipAction?.Dispose(); }

    public void Play()
    {
        if (playing || !isActiveAndEnabled) return;
        playing = true;
        cam = Camera.main;
        skipAction.Enable();

        if (player.TryGetComponent(out PlayerHealth health)) health.enabled = false;
        if (player.TryGetComponent(out UmbrellaAttack attack)) attack.enabled = false;
        if (player.TryGetComponent(out PowerUpReceiver items)) items.enabled = false;

        float gap = stalker.Gap;
        followsTrail = stalker.RunFreely(HouseEndingTiming.RunRate(gap, InsideTrail));
        arrival = followsTrail ? HouseEndingTiming.Arrival(gap, InsideTrail) : HouseEndingTiming.LatestArrival;
        grow = HouseEndingTiming.Grow(arrival);
        state = Villain.Running;
        villainY = GroundY;
    }

    void Update()
    {
        if (!playing) return;
        if (Time.timeScale == 0f) { wasPaused = true; return; }
        // The Enter that closes the pause menu must not skip the scene on the same frame.
        if (!wasPaused && skipAction.WasPressedThisFrame()) { Finish(); return; }
        wasPaused = false;

        float dt = Time.deltaTime;
        time += dt;
        MoveBren(dt);
        GrowBubble(dt);
        MoveVillain(dt);
        ShowBubble();
        if (state == Villain.Gone && doorClosed && stateTime >= QuietSeconds) Finish();
    }

    void Finish()
    {
        playing = false;
        skipAction.Disable();
        Finished?.Invoke();
    }

    void MoveBren(float dt)
    {
        if (doorClosed) return;
        if (!atDoor)
        {
            float left = DoorX - player.transform.position.x;
            bool there = Mathf.Abs(left) <= DoorReach;
            player.WalkAlone(there ? 0f : Mathf.Sign(left));
            if (!there || player.transform.position.y - FeetBelowRoot - GroundY > LandedHeight) return;
            atDoor = true;
            playerSprite.enabled = false;
            door.enabled = true;
        }
        doorTime += dt;
        if (doorTime >= Step * doorFrames.Length)
        {
            doorClosed = true;
            door.enabled = false;
            playerLight.enabled = false;
            return;
        }
        door.sprite = doorFrames[HouseEndingTiming.Frame(doorTime, Step, doorFrames.Length)];
    }

    void GrowBubble(float dt)
    {
        if (bubbleOpen) { bubbleTime += dt; return; }
        if (!HouseEndingTiming.BubbleStarts(time, doorClosed, arrival)) return;
        bubbleOpen = true;
        bubble.enabled = true;
        Play(Sfx.Checkpoint);
    }

    void MoveVillain(float dt)
    {
        stateTime += dt;
        switch (state)
        {
            case Villain.Running: Run(dt); break;
            case Villain.Hitting: Hit(); break;
            case Villain.Fleeing:
                villainX -= FleeSpeed * dt;
                ShowRunning(true);
                if (villainX < cam.transform.position.x - cam.orthographicSize * cam.aspect - 2f)
                {
                    villain.enabled = false;
                    Enter(Villain.Gone);
                }
                break;
        }
    }

    void Run(float dt)
    {
        float contact = DoorX + ContactX;
        if (!holding)
        {
            if (followsTrail)
            {
                villainX = stalker.transform.position.x;
                villainY = stalker.transform.position.y - FeetBelowRoot;
                holding = villainX >= contact || stalker.Gap <= 0f;
                if (holding) stalker.StopRunning();
            }
            else
            {
                villainX = contact - Mathf.Max(0f, arrival - time) * VillainSpeed;
                holding = villainX >= contact;
            }
        }
        if (holding || !followsTrail) ShowRunning(false);
        if (!holding || !BubbleClosed) return;
        hitFromX = villainX;
        thrown = false;
        Enter(Villain.Hitting);
        Play(Sfx.LilyLand);
        Hit();
    }

    void Hit()
    {
        float t = stateTime, x = DoorX + PushX;
        int push = (int)(Mathf.Max(0f, t - HitEnd) / (2f * Step)) & 1;
        villainY = Mathf.MoveTowards(villainY, GroundY, FallSpeed * Time.deltaTime);
        float hop = 0f;
        int frame;
        if (t < HitEnd) { frame = 0; x = Mathf.Lerp(hitFromX, x, t / SlideSeconds); }
        else if (t < PushEnd) { frame = 1 + push; x += push / 16f; }
        else
        {
            if (!thrown) { thrown = true; Play(Sfx.LilySink); }
            float u = Mathf.Clamp01((t - PushEnd) / (ThrownEnd - PushEnd));
            x -= (4f + 14f * (1f - (1f - u) * (1f - u))) / 16f;
            hop = 6f / 16f * Mathf.Sin(Mathf.PI * u);
            frame = t < ThrownEnd ? 3 : 4 + ((int)(t / (2f * Step)) & 1);
        }
        villainX = x;
        villain.flipX = false;
        Show(villainFrames[frame], hop);
        if (t >= ScaredEnd) Enter(Villain.Fleeing);
    }

    void Enter(Villain next)
    {
        state = next;
        stateTime = 0f;
    }

    void ShowRunning(bool left)
    {
        villainY = state == Villain.Running ? villainY : GroundY;
        villain.flipX = left;
        Show(runFrames[(int)(time * RunFps) % runFrames.Length], 0f);
    }

    void Show(Sprite frame, float hop)
    {
        villain.enabled = true;
        villain.sprite = frame;
        villain.transform.position = new Vector3(villainX, villainY + hop, 0f);
    }

    void ShowBubble()
    {
        if (!bubbleOpen) return;
        if (bubbleTime < grow) { bubble.sprite = growFrames[HouseEndingTiming.Frame(bubbleTime, grow / growFrames.Length, growFrames.Length)]; return; }
        sparkles.Show();
        float back = stateTime - PushEnd;
        if (state == Villain.Hitting && back < 0f)
        {
            int i = (int)(stateTime / Step);
            bubble.sprite = hitFrames[i < HitFrames ? i : HitFrames + ((int)((stateTime - HitEnd) / (2f * Step)) & 1)];
        }
        else if (state == Villain.Hitting && back < Step * releaseFrames.Length) bubble.sprite = releaseFrames[HouseEndingTiming.Frame(back, Step, releaseFrames.Length)];
        else if (state == Villain.Gone && stateTime < Step * glowFrames.Length) bubble.sprite = glowFrames[HouseEndingTiming.Frame(stateTime, Step, glowFrames.Length)];
        else bubble.sprite = idleFrames[(int)(time * IdleFps) % idleFrames.Length];
    }

    static void Play(Sfx id)
    {
        if (AudioManager.Instance != null) AudioManager.Instance.Play(id);
    }
}
