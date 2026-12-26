using UnityEngine;

public enum TutorialAction { Walk, Jump, Glide, Attack, Climb }

[System.Serializable]
public struct TutorialStep
{
    public TutorialAction action;
    public float fromX, untilX;
    public GameObject keyboard, gamepad;

    // Ties go to the hint whose stretch started closest, so a new hint always wins over an older one.
    public static int Pick(TutorialStep[] steps, int done, float x)
    {
        int best = -1;
        for (int i = 0; i < steps.Length; i++)
        {
            if ((done & (1 << i)) != 0 || x < steps[i].fromX || x > steps[i].untilX) continue;
            if (best < 0 || steps[i].fromX > steps[best].fromX) best = i;
        }
        return best;
    }
}

public class TutorialHints : MonoBehaviour
{
    const float WalkedEnough = 2f;
    const float MinSeconds = 1.2f;     // Minimum time on screen, so there is time to read it.
    const float AfterSeconds = 0.4f;

    [SerializeField] PlayerController player;
    [SerializeField] TutorialStep[] steps;

    UmbrellaAttack attack;
    int done, shown = -1;
    float shownFor, leaveIn, walked, lastX;
    bool shownGamepad;

    public GameObject Current => shown < 0 ? null : View(shown, shownGamepad);

    void Awake()
    {
        bool ok = player != null && steps != null && steps.Length > 0;
        for (int i = 0; ok && i < steps.Length; i++) ok = steps[i].keyboard != null && steps[i].gamepad != null;
        if (ok) attack = player.GetComponent<UmbrellaAttack>();
        if (!ok || attack == null)
        {
            Debug.LogError($"{name}: TutorialHints com referência vazia, ou a jogadora está sem UmbrellaAttack.", this);
            enabled = false;
            return;
        }
        for (int i = 0; i < steps.Length; i++)
        {
            steps[i].keyboard.SetActive(false);
            steps[i].gamepad.SetActive(false);
        }
        lastX = player.transform.position.x;
    }

    void OnEnable()
    {
        player.Jumped += OnJump;
        player.GlideOpened += OnGlide;
        attack.Swung += OnAttack;
    }

    void OnDisable()
    {
        if (player != null)
        {
            player.Jumped -= OnJump;
            player.GlideOpened -= OnGlide;
        }
        if (attack != null) attack.Swung -= OnAttack;
    }

    void OnJump() => Complete(TutorialAction.Jump);
    void OnGlide() => Complete(TutorialAction.Glide);
    void OnAttack() => Complete(TutorialAction.Attack);

    // Only the hint on screen counts: gliding by accident on the first jump must not skip the glide hint.
    void Complete(TutorialAction action)
    {
        if (shown < 0 || steps[shown].action != action || IsDone(shown)) return;
        done |= 1 << shown;
        leaveIn = Mathf.Max(AfterSeconds, MinSeconds - shownFor);
    }

    bool IsDone(int i) => (done & (1 << i)) != 0;

    void Update()
    {
        float dt = Time.deltaTime;
        if (dt == 0f) return;
        float x = player.transform.position.x;
        if (shown >= 0)
        {
            shownFor += dt;
            if (steps[shown].action == TutorialAction.Walk)
            {
                walked += Mathf.Min(Mathf.Abs(x - lastX), 0.5f);   // Respawning far away does not count as walking.
                if (walked >= WalkedEnough) Complete(TutorialAction.Walk);
            }
            if (player.Climbing) Complete(TutorialAction.Climb);
        }
        lastX = x;

        int next = shown;
        if (shown >= 0 && IsDone(shown))
        {
            leaveIn -= dt;
            if (leaveIn <= 0f) next = TutorialStep.Pick(steps, done, x);
        }
        else next = TutorialStep.Pick(steps, done, x);
        if (next != shown || (next >= 0 && player.UsingGamepad != shownGamepad)) Show(next);
    }

    void Show(int next)
    {
        if (shown >= 0) View(shown, shownGamepad).SetActive(false);
        if (next != shown) shownFor = 0f;
        shown = next;
        shownGamepad = player.UsingGamepad;
        if (shown >= 0) View(shown, shownGamepad).SetActive(true);
    }

    GameObject View(int i, bool gamepad) => gamepad ? steps[i].gamepad : steps[i].keyboard;
}
