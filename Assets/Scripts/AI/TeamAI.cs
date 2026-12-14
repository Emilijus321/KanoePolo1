using System.Collections.Generic;
using UnityEngine;

public enum AIRole { Center, LowLeft, LowRight, WingLeft, WingRight }

public class TeamAI : MonoBehaviour
{
    [Header("Komanda (tvarka: vartininkas/centras, zemasis kairys, zemasis desinys, kairys metikas, desinys metikas)")]
    public TeamSide team = TeamSide.A;
    public List<PlayerAI> players = new List<PlayerAI>();
    public Ball ball;                 
    public BallSprint ballSprint;
    public GoalRestart goalRestart;

    [Header("Gynyba (x - metrai nuo savo vartu, y - i sona)")]
    public Vector2 lowDefender = new Vector2(2.5f, 1.8f);
    public Vector2 highDefender = new Vector2(5f, 4.5f);
    public float zoneShift = 0.35f;          
    public float maxZoneShift = 2.5f;
    public float pressMaxDistance = 40f;       
    public float lowReactDistance = 2.5f;     

    [Header("Gynyba: piramide prie vartininko")]
    public float lowTipDistance = 3.2f;   
    public float lowTipGap = 0.4f;        
    public float lowAngle = 45f;           
    public float kayakHalfLength = 1.7f; 
    public float lowZoneShift = 0.15f;     
    public float keeperClearance = 1f;

    [Header("Uzribis ir kampinis")]
    public float markDistance = 2.5f;

    [Header("Puolimas (x - metrai nuo varzovu vartu, y - i sona)")]
    public Vector2 topCenter = new Vector2(10.5f, 0f);
    public Vector2 topWing = new Vector2(9.5f, 6f);
    public Vector2 cutSpot = new Vector2(5.5f, 2.5f);
    public float pushSideOffset = 1.2f;       
    public float pushSearchRadius = 4f;

    [Header("Kombinacija: centras + uzeinantis metikas")]
    public float minCutTime = 0.6f;          
    public float passWindowDistance = 8f;    
    public float cutTimeout = 3.5f;           
    public float maxCenterHold = 4f;         

    [Header("Sprendimai su kamuoliu")]
    public Vector2 holdTime = new Vector2(0.4f, 1f);
    public float shootMinDistance = 3.5f;
    public float shootMaxDistance = 7.5f;
    public float shootMaxSide = 4.5f;
    [Range(0f, 1f)] public float perfectChance = 0.25f;
    [Range(0f, 1f)] public float goodChance = 0.35f;
    [Range(0f, 1f)] public float okChance = 0.3f;

    [Header("Pavargimas pagal vaidmeni (1 = normaliai)")]
    public float centerFatigue = 0.8f;
    public float lowFatigue = 1.4f;
    public float wingFatigue = 1f;

    [Header("Laisvas kamuolys")]
    public int chasers = 1;
    public float chaseMaxHeight = 0.3f;
    public float chaseLead = 0.35f;

    [Header("Shot clock")]
    public float urgentShotClock = 10f;
    public float urgentShootDistance = 12f;
    public float urgentShootSide = 8f;

    public bool Attacking { get; private set; }

    Goal ownGoal;
    Goal attackGoal;
    bool hasPossessionInfo;
    TeamSide lastPossession;
    readonly List<PlayerAI> chaseList = new List<PlayerAI>();
    readonly List<PlayerAI> slots = new List<PlayerAI>();   
    PlayerAI cutter;
    float cutStart;
    Rigidbody2D ballRb;
    RulesManager rules;

    void Awake()
    {
        if (ball == null) ball = FindFirstObjectByType<Ball>();
        if (ballSprint == null) ballSprint = FindFirstObjectByType<BallSprint>();
        if (goalRestart == null) goalRestart = FindFirstObjectByType<GoalRestart>();
        if (ball != null) ballRb = ball.GetComponent<Rigidbody2D>();
        rules = FindFirstObjectByType<RulesManager>();
    }

    void Update()
    {
        if (ball == null || PauseMenu.IsPaused) return;

        bool canAct = GameManager.Instance == null || GameManager.Instance.State == MatchState.Playing;
        if (ballSprint != null && ballSprint.Running) canAct = false;
        if (PenaltyShotRule.Active) canAct = false;
        foreach (PlayerAI p in players) if (p != null) p.SetActive(canAct);
        if (!canAct || !FindGoals()) { cutter = null; return; }

        BuildSlots();

        if (goalRestart != null && GoalRestart.Active) { RestartBehaviour(); return; }

        if (OutOfBounds.SetPieceActive) { SetPieceBehaviour(); return; }

        BallHandler owner = ball.Owner;
        if (owner != null) { hasPossessionInfo = true; lastPossession = owner.team; }
        Attacking = owner != null ? owner.team == team : hasPossessionInfo && lastPossession == team;
        if (owner == null && ball.RestrictPickup) Attacking = ball.AllowedTeam == team;

        Vector2 ballPos = ball.transform.position;

        UpdateCut(owner);

        chaseList.Clear();
        bool mayChase = !ball.PickupLocked && (!ball.RestrictPickup || ball.AllowedTeam == team);
        bool loose = ball.Kind == ThrowKind.None;
        if (owner == null && !ball.InNet && mayChase && (loose || ball.Height <= chaseMaxHeight)) FindChasers(ballPos);
        Vector2 chasePos = ballRb != null ? ballPos + ballRb.linearVelocity * chaseLead : ballPos;

        PlayerAI presser = null;
        if (owner != null && owner.team != team &&
            Vector2.Distance(owner.transform.position, ownGoal.transform.position) <= pressMaxDistance)
            presser = BestResponder(owner.transform.position, null);

        for (int i = 0; i < slots.Count; i++)
        {
            PlayerAI p = slots[i];
            if (p == null || !p.IsAIControlled) continue;

            AIRole role = (AIRole)Mathf.Min(i, 4);

            if (p.Handler.HasBall) { DecideWithBall(p, role); continue; }
            if (chaseList.Contains(p)) { p.Chase(chasePos); continue; }
            if (p == presser) { p.Press(owner); continue; }

            if (Attacking) AttackRole(p, role, ballPos);
            else DefendRole(p, role, ballPos);
        }
    }

    // ---------- Vaidmenys ----------
    void BuildSlots()
    {
        slots.Clear();
        foreach (PlayerAI p in players)
            if (p != null && p.isActiveAndEnabled) slots.Add(p);
        SwapIfHuman(AIRole.LowLeft, AIRole.WingLeft);
        SwapIfHuman(AIRole.LowRight, AIRole.WingRight);

        for (int i = 0; i < slots.Count; i++)
        {
            Fatigue f = slots[i].Fatigue;
            if (f == null) continue;
            AIRole role = (AIRole)Mathf.Min(i, 4);
            f.RoleFactor = role == AIRole.Center ? centerFatigue
                         : (role == AIRole.LowLeft || role == AIRole.LowRight) ? lowFatigue
                         : wingFatigue;
        }
    }

    void SwapIfHuman(AIRole low, AIRole wing)
    {
        int a = (int)low;
        int b = (int)wing;
        if (b >= slots.Count) return;

        PlayerAI lowPlayer = slots[a];
        PlayerAI wingPlayer = slots[b];
        if (lowPlayer != null && wingPlayer != null && !lowPlayer.IsAIControlled && wingPlayer.IsAIControlled)
        {
            slots[a] = wingPlayer;
            slots[b] = lowPlayer;
        }
    }

    PlayerAI RolePlayer(AIRole role)
    {
        int i = (int)role;
        return i < slots.Count ? slots[i] : null;
    }

    static bool IsLow(int slotIndex)
    {
        return slotIndex == (int)AIRole.LowLeft || slotIndex == (int)AIRole.LowRight;
    }
    PlayerAI BestResponder(Vector2 pos, List<PlayerAI> exclude)
    {
        PlayerAI best = null;
        float bestD = float.MaxValue;

        for (int i = 0; i < slots.Count; i++)
        {
            PlayerAI p = slots[i];
            if (p == null || !p.IsAIControlled || p.IsKeeping || p.Handler.IsCapsized) continue;
            if (exclude != null && exclude.Contains(p)) continue;

            float d = Vector2.Distance(p.transform.position, pos);
            if (IsLow(i) && d > lowReactDistance) continue;                 
            if (!Attacking && i == (int)AIRole.Center) continue;            

            if (d < bestD) { bestD = d; best = p; }
        }
        return best;
    }

    // ---------- Kombinacija: kuris metikas uzeina ----------

    void UpdateCut(BallHandler owner)
    {
        if (!Attacking) { cutter = null; return; }

        PlayerAI center = RolePlayer(AIRole.Center);
        BallHandler centerHandler = center != null ? center.Handler : null;
        bool centerHasBall = centerHandler != null && owner == centerHandler;

        if (centerHasBall && (cutter == null || cutStart < center.CaughtAt)) { StartCut(null); return; }

        if (cutter == null) return;
        if (cutter.Handler.IsCapsized) { cutter = null; return; }

        if (owner != null && owner != cutter.Handler && owner != centerHandler) { cutter = null; return; }

        if (centerHasBall && Time.time - cutStart > cutTimeout) StartCut(cutter);
    }

    void RestartBehaviour()
    {
        Vector2 ballPos = ball.transform.position;
        bool conceding = goalRestart.RestartTeam == team;

        chaseList.Clear();
        if (conceding && ball.Owner == null && !ball.InNet && ball.Height <= chaseMaxHeight)
        {
            PlayerAI c = NearestTeammate(ballPos);
            if (c != null) chaseList.Add(c);
        }

        for (int i = 0; i < slots.Count; i++)
        {
            PlayerAI p = slots[i];
            if (p == null || !p.IsAIControlled) continue;
            AIRole role = (AIRole)Mathf.Min(i, 4);

            if (!conceding) { DefendRole(p, role, ballPos); continue; }

            p.Goalkeep(false);
            if (p.Handler.HasBall) { RestartCarrier(p); continue; }
            if (chaseList.Contains(p)) { p.Chase(ballPos); continue; }

            p.Hold(goalRestart.LineupSpot(team, i), goalRestart.LineupFace(team, i));
        }
    }
    void RestartCarrier(PlayerAI p)
    {
        if (p.HasPlan) return;
        Vector2 pos = p.transform.position;
        float toCenter = Vector2.Distance(pos, Vector2.zero);

        if (toCenter <= goalRestart.centerRadius)
        {
            p.FaceWhileHolding(attackGoal.transform.position);
            return;
        }

        if (Time.time < p.CaughtAt + 0.3f) return;

        foreach (PlayerAI m in slots)
        {
            if (m == null || m == p || m.Handler.IsCapsized) continue;
            float d = Vector2.Distance(m.transform.position, Vector2.zero);
            if (d <= goalRestart.centerRadius && Vector2.Distance(pos, m.transform.position) <= p.Handler.maxPassDistance)
            {
                p.PlanPass(m.Handler, false);
                return;
            }
        }

        float power = Mathf.InverseLerp(p.Handler.minDribbleDistance, p.Handler.maxDribbleDistance, toCenter);
        p.PlanDribble(Vector2.zero, power);
    }

    PlayerAI NearestTeammate(Vector2 pos)
    {
        PlayerAI best = null;
        float bestD = float.MaxValue;
        foreach (PlayerAI p in slots)
        {
            if (p == null || !p.IsAIControlled || p.Handler.IsCapsized) continue;
            float d = Vector2.Distance(p.transform.position, pos);
            if (d < bestD) { bestD = d; best = p; }
        }
        return best;
    }

    // ---------- Uzribis ir kampinis ----------
    void SetPieceBehaviour()
    {
        Vector2 ballPos = ball.transform.position;
        Vector2 spot = OutOfBounds.SetPieceSpot;
        bool attacking = OutOfBounds.SetPieceTeam == team;
        Attacking = attacking;
        cutter = null;

        chaseList.Clear();
        bool mayTake = attacking ? !OutOfBounds.HelperAllowed : OutOfBounds.HelperAllowed;
        if (ball.Owner == null && mayTake && !ball.PickupLocked && ball.Height <= chaseMaxHeight)
        {
            PlayerAI c = NearestFieldPlayer(ballPos, null);
            if (c != null) chaseList.Add(c);
        }

        PlayerAI marker = attacking ? null : NearestFieldPlayer(spot, chaseList);
        Vector2 toGoal = ((Vector2)ownGoal.transform.position - spot).normalized;

        for (int i = 0; i < slots.Count; i++)
        {
            PlayerAI p = slots[i];
            if (p == null || !p.IsAIControlled) continue;
            AIRole role = (AIRole)Mathf.Min(i, 4);

            if (p.Handler.HasBall)
            {
                if (!attacking) HelperThrow(p, spot);
                else if (p.Handler.BallOnDeck) p.Hold(spot, OutOfBounds.SetPieceFace);
                continue;
            }
            if (chaseList.Contains(p)) { p.Chase(ballPos); continue; }
            if (p == marker) { p.Hold(spot + toGoal * markDistance, spot); continue; }

            if (attacking) AttackRole(p, role, ballPos);
            else DefendRole(p, role, ballPos);
        }
    }

    void HelperThrow(PlayerAI p, Vector2 spot)
    {
        if (Time.time < p.CaughtAt + 0.4f) return;
        float d = Vector2.Distance(p.Handler.HoldPoint.position, spot);
        ball.TossTo(spot, Mathf.Clamp(d / 10f, 0.4f, 1.2f), p.Handler);
    }

    PlayerAI NearestFieldPlayer(Vector2 pos, List<PlayerAI> exclude)
    {
        PlayerAI best = null;
        float bestD = float.MaxValue;
        foreach (PlayerAI p in slots)
        {
            if (p == null || !p.IsAIControlled || p.IsKeeping || p.Handler.IsCapsized) continue;
            if (exclude != null && exclude.Contains(p)) continue;
            float d = Vector2.Distance(p.transform.position, pos);
            if (d < bestD) { bestD = d; best = p; }
        }
        return best;
    }

    void StartCut(PlayerAI previous)
    {
        PlayerAI left = RolePlayer(AIRole.WingLeft);
        PlayerAI right = RolePlayer(AIRole.WingRight);
        bool leftOk = left != null && !left.Handler.IsCapsized;
        bool rightOk = right != null && !right.Handler.IsCapsized;

        if (previous != null)
        {
            if (previous == left && rightOk) leftOk = false;
            else if (previous == right && leftOk) rightOk = false;
        }

        PlayerAI chosen = null;
        if (leftOk && rightOk)
        {
            float spaceLeft = NearestOpponentDistance(Spot(attackGoal, cutSpot.x, -cutSpot.y));
            float spaceRight = NearestOpponentDistance(Spot(attackGoal, cutSpot.x, cutSpot.y));
            chosen = spaceLeft >= spaceRight ? left : right;
        }
        else if (leftOk) chosen = left;
        else if (rightOk) chosen = right;

        cutter = chosen;
        cutStart = Time.time;
    }

    // ---------- Gynyba ----------
    void DefendRole(PlayerAI p, AIRole role, Vector2 ballPos)
    {
        float shift = Mathf.Clamp((ballPos.y - ownGoal.transform.position.y) * zoneShift, -maxZoneShift, maxZoneShift);

        if (role == AIRole.Center) { p.Goalkeep(true); return; }
        p.Goalkeep(false);

        switch (role)
        {
            case AIRole.LowLeft: PlaceLowDefender(p, -1f, ballPos); break;
            case AIRole.LowRight: PlaceLowDefender(p, 1f, ballPos); break;
            case AIRole.WingLeft: p.MoveTo(Spot(ownGoal, highDefender.x, -highDefender.y + shift), ballPos); break;
            default: p.MoveTo(Spot(ownGoal, highDefender.x, highDefender.y + shift), ballPos); break;
        }
    }
    void PlaceLowDefender(PlayerAI p, float side, Vector2 ballPos)
    {
        float shift = Mathf.Clamp((ballPos.y - ownGoal.transform.position.y) * lowZoneShift, -1f, 1f);

        float tipDistance = lowTipDistance;
        PlayerAI keeperPlayer = RolePlayer(AIRole.Center);
        Goalkeeper gk = keeperPlayer != null ? keeperPlayer.GetComponent<Goalkeeper>() : null;
        if (gk != null)
            tipDistance = Mathf.Max(lowTipDistance, gk.distanceFromLine + kayakHalfLength + keeperClearance);

        Vector2 tip = Spot(ownGoal, tipDistance, side * lowTipGap * 0.5f + shift);
        float outward = Mathf.Sign(ownGoal.transform.position.x);
        float rad = lowAngle * Mathf.Deg2Rad;
        Vector2 dir = new Vector2(-outward * Mathf.Cos(rad), -side * Mathf.Sin(rad));

        Vector2 center = tip - dir * kayakHalfLength;

        p.Hold(center, tip + dir * 3f);
    }

    // ---------- Puolimas ----------
    void AttackRole(PlayerAI p, AIRole role, Vector2 ballPos)
    {
        p.Goalkeep(false);
        Vector2 goalPos = attackGoal.transform.position;

        switch (role)
        {
            case AIRole.Center:
                p.MoveTo(Spot(attackGoal, topCenter.x, topCenter.y), ballPos);
                break;

            case AIRole.WingLeft:
            case AIRole.WingRight:
                {
                    float side = role == AIRole.WingLeft ? -1f : 1f;
                    if (p == cutter) p.MoveTo(Spot(attackGoal, cutSpot.x, side * cutSpot.y), ballPos);   // uzeina
                    else p.MoveTo(Spot(attackGoal, topWing.x, side * topWing.y), ballPos);               // laukia virsuje
                    break;
                }

            default:
                {
                    float side = role == AIRole.LowLeft ? -1f : 1f;
                    Vector2 defenderSpot = Spot(attackGoal, lowDefender.x, side * lowDefender.y);
                    BallHandler defender = NearestOpponent(defenderSpot, pushSearchRadius);
                    if (defender != null) p.Push(defender.transform, new Vector2(0f, side * pushSideOffset));
                    else p.MoveTo(Spot(attackGoal, lowDefender.x, side * (lowDefender.y + 0.7f)), goalPos);
                    break;
                }
        }
    }

    // ---------- Sprendimai su kamuoliu ----------
    void DecideWithBall(PlayerAI p, AIRole role)
    {
        if (p.HasPlan) return;

        if (p.Handler == OutOfBounds.ProtectedTaker)
        {
            PlayerAI receiver = BestPassTarget(p, role);
            if (receiver != null)
                p.PlanPass(receiver.Handler, OpponentNearLine(p.transform.position, receiver.transform.position, 1.2f));
            else
                p.PlanDribble(OutOfBounds.SetPieceFace, 1f);
            return;
        }
        if (p.HoldDelay < 0f) p.HoldDelay = Random.Range(holdTime.x, holdTime.y);

        Vector2 pos = p.transform.position;
        Vector2 goalPos = attackGoal.transform.position;
        float dist = Vector2.Distance(pos, goalPos);
        float sideDist = Mathf.Abs(pos.y - goalPos.y);
        bool urgent = rules != null && rules.HasPossession && rules.PossessionTeam == team && rules.ShotClock <= urgentShotClock;

        if (urgent && dist <= urgentShootDistance && sideDist <= urgentShootSide)
        {
            p.PlanShoot(goalPos, RandomShotMeter());
            return;
        }

        if (!urgent && role == AIRole.Center && cutter != null && cutter != p && Time.time - p.CaughtAt < maxCenterHold)
        {
            p.FaceWhileHolding(cutter.transform.position);
            float cutterDist = Vector2.Distance(cutter.transform.position, goalPos);
            bool ready = Time.time - cutStart >= minCutTime && Time.time >= p.CaughtAt + p.HoldDelay;
            if (ready && cutterDist <= passWindowDistance)
                p.PlanPass(cutter.Handler, OpponentNearLine(pos, cutter.transform.position, 1.2f));
            return;
        }

        if (!urgent && Time.time < p.CaughtAt + p.HoldDelay) return;

        bool wing = role == AIRole.WingLeft || role == AIRole.WingRight;
        bool canShoot =
            (wing && dist >= shootMinDistance && dist <= shootMaxDistance) ||
            (role == AIRole.Center && dist <= shootMinDistance + 1.5f) ||
            ((role == AIRole.LowLeft || role == AIRole.LowRight) && dist <= shootMinDistance);

        if (canShoot && sideDist <= shootMaxSide)
        {
            p.PlanShoot(goalPos, RandomShotMeter());
            return;
        }

        PlayerAI mate = BestPassTarget(p, role);
        if (mate != null)
        {
            p.PlanPass(mate.Handler, OpponentNearLine(pos, mate.transform.position, 1.2f));
            return;
        }

        p.PlanDribble(goalPos, 0.6f);
    }

    float RandomShotMeter()
    {
        float r = Random.value;
        if (r < perfectChance) return 0.95f;                         
        if (r < perfectChance + goodChance) return 0.8f;             
        if (r < perfectChance + goodChance + okChance) return 0.55f; 
        return 0.3f;                                                 
    }

    PlayerAI BestPassTarget(PlayerAI from, AIRole fromRole)
    {
        PlayerAI best = null;
        float bestScore = float.MinValue;
        Vector2 fromPos = from.transform.position;
        Vector2 goalPos = attackGoal.transform.position;

        for (int i = 0; i < slots.Count; i++)
        {
            PlayerAI m = slots[i];
            if (m == null || m == from || m.Handler.IsCapsized) continue;

            Vector2 mPos = m.transform.position;
            float d = Vector2.Distance(fromPos, mPos);
            if (d < 2f || d > from.Handler.maxPassDistance) continue;

            AIRole r = (AIRole)Mathf.Min(i, 4);
            float score = Mathf.Min(NearestOpponentDistance(mPos), 6f);                            // kuo laisvesnis
            score += (Vector2.Distance(fromPos, goalPos) - Vector2.Distance(mPos, goalPos)) * 0.3f;  // kuo arciau vartu
            bool toWing = r == AIRole.WingLeft || r == AIRole.WingRight;
            if (fromRole == AIRole.Center && toWing) score += 3f;     // centras skirsto metikams
            if (fromRole != AIRole.Center && r == AIRole.Center) score += 3f;   // kiti grazina centrui
            if (r == AIRole.LowLeft || r == AIRole.LowRight) score -= 4f;      // zemiesiems retai
            score += Random.Range(0f, 1f);                            // kad nebutu nuspejama

            if (score > bestScore) { bestScore = score; best = m; }
        }
        return best;
    }

    // ---------- Pagalbiniai ----------
    bool FindGoals()
    {
        ownGoal = null;
        attackGoal = null;
        foreach (Goal g in Goal.All)
        {
            if (g.defendingTeam == team) ownGoal = g;
            else attackGoal = g;
        }
        return ownGoal != null && attackGoal != null;
    }
    static Vector2 Spot(Goal g, float fromLine, float side)
    {
        Vector2 c = g.transform.position;
        float outward = Mathf.Sign(c.x);
        return new Vector2(c.x - outward * fromLine, c.y + side);
    }

    void FindChasers(Vector2 ballPos)
    {
        for (int n = 0; n < chasers; n++)
        {
            PlayerAI best = BestResponder(ballPos, chaseList);
            if (best != null) chaseList.Add(best);
        }
    }

    BallHandler NearestOpponent(Vector2 pos, float maxDistance)
    {
        BallHandler best = null;
        float bestD = maxDistance;
        foreach (BallHandler h in BallHandler.All)
        {
            if (h.team == team) continue;
            Goalkeeper keeper = h.GetComponent<Goalkeeper>();
            if (keeper != null && keeper.IsGoalkeeping) continue;
            float d = Vector2.Distance(h.transform.position, pos);
            if (d < bestD) { bestD = d; best = h; }
        }
        return best;
    }

    float NearestOpponentDistance(Vector2 pos)
    {
        float best = float.MaxValue;
        foreach (BallHandler h in BallHandler.All)
            if (h.team != team) best = Mathf.Min(best, Vector2.Distance(h.transform.position, pos));
        return best;
    }

    bool OpponentNearLine(Vector2 a, Vector2 b, float radius)
    {
        foreach (BallHandler h in BallHandler.All)
        {
            if (h.team == team) continue;
            if (DistanceToSegment(h.transform.position, a, b) < radius) return true;
        }
        return false;
    }

    static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 0.0001f));
        return Vector2.Distance(p, a + ab * t);
    }
}