using System.Collections;
using UnityEngine;

public class OutOfBounds : MonoBehaviour
{
    public static bool Active { get; private set; }  

    [Header("Nuorodos (jei tuscia - suras pats)")]
    public Ball ball;
    public HUDController hud;

    [Header("Aiksteles ribos (jei yra BuoyLine - paims is jo)")]
    public float fieldLength = 35f;
    public float fieldWidth = 23f;

    [Header("Uzribis")]
    public float outMargin = 0.2f;       
    public float insideOffset = 0.6f;     
    public float restartDelay = 1f;       
    public bool heldBallCanGoOut = true;  
    public float throwInGrace = 1f;      
    public string outText = "UZRIBIS!";

    public TeamSide AwardedTeam { get; private set; }

    bool restricting;            
    BallHandler throwInTaker;  
    float graceUntil = -1f;   

    void Awake()
    {
        Active = false;
        if (ball == null) ball = FindFirstObjectByType<Ball>();
        if (hud == null) hud = FindFirstObjectByType<HUDController>();

        BuoyLine buoys = FindFirstObjectByType<BuoyLine>();
        if (buoys != null)
        {
            fieldLength = buoys.fieldLength;
            fieldWidth = buoys.fieldWidth;
        }
    }

    void OnEnable()
    {
        Ball.Caught += OnCaught;
        Ball.BallReset += OnBallReset;
    }

    void OnDisable()
    {
        Ball.Caught -= OnCaught;
        Ball.BallReset -= OnBallReset;
        Active = false;
        restricting = false;
        throwInTaker = null;
        graceUntil = -1f;
    }

    void FixedUpdate()
    {
        if (Active || ball == null || ball.InNet || !ball.HasLastTouch) return;
        if (GameManager.Instance != null && GameManager.Instance.State != MatchState.Playing) return;

        Vector2 p = ball.transform.position;

        if (throwInTaker != null)
        {
            if (ball.Owner == throwInTaker) return;
            throwInTaker = null;                     
            graceUntil = Time.time + throwInGrace;   
        }

        if (graceUntil > 0f)
        {
            if (IsInside(p, 0f) || ball.Owner != null) graceUntil = -1f;   
            else if (Time.time < graceUntil) return;                       
            else graceUntil = -1f;                                         
        }

        if (ball.Owner != null && !heldBallCanGoOut) return;

        if (!IsInside(p, outMargin)) StartCoroutine(HandleOut(p));
    }

    bool IsInside(Vector2 p, float margin)
    {
        return Mathf.Abs(p.x) <= fieldLength / 2f + margin &&
               Mathf.Abs(p.y) <= fieldWidth / 2f + margin;
    }

    IEnumerator HandleOut(Vector2 exitPoint)
    {
        Active = true;
        bool duringGoalRestart = GoalRestart.Active;
        throwInTaker = null;
        graceUntil = -1f;

        if (ball.Owner != null) ball.ThrowIn(exitPoint, 0f);

        ball.PickupLocked = true;   

        if (!duringGoalRestart)
        {
            AwardedTeam = ball.LastTouchTeam == TeamSide.A ? TeamSide.B : TeamSide.A;
            ball.RestrictPickup = true;
            ball.AllowedTeam = AwardedTeam;
            restricting = true;

            GameSounds.PlayWhistle();
            if (hud != null) hud.ShowMessage(outText, restartDelay + 0.5f);
        }

        yield return new WaitForSeconds(restartDelay);

        float maxX = fieldLength / 2f - insideOffset;
        float maxY = fieldWidth / 2f - insideOffset;
        Vector2 spot = new Vector2(Mathf.Clamp(exitPoint.x, -maxX, maxX),
                                   Mathf.Clamp(exitPoint.y, -maxY, maxY));

        ball.ThrowIn(spot, 0f);
        ball.PickupLocked = false;
        Active = false;
    }

    void OnCaught(BallHandler handler)
    {
        if (restricting && handler.team == AwardedTeam)
        {
            ball.RestrictPickup = false;
            restricting = false;
            throwInTaker = handler;
        }
    }

    void OnBallReset()
    {
        if (restricting) ball.RestrictPickup = false;
        restricting = false;
        throwInTaker = null;
        graceUntil = -1f;
    }
}
