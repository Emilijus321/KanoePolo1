using System.Collections.Generic;
using UnityEngine;

public class GoalkeeperPushRule : MonoBehaviour
{
    // ---------- Taisykle ----------
    [Header("Taisykle")]
    public float foulTime = 1f;
    public float gapTolerance = 0.5f;
    [Range(-1f, 1f)] public float minAlign = 0.3f;
    public int priority = 1;
    public string text = "Pushing the goalkeeper!";
    public bool debugLog = false;

    class PushTimer
    {
        public float time;
        public float lastSeen;
    }

    readonly Dictionary<(BallHandler, BallHandler), PushTimer> timers = new Dictionary<(BallHandler, BallHandler), PushTimer>();
    readonly List<(BallHandler, BallHandler)> remove = new List<(BallHandler, BallHandler)>();

    void FixedUpdate()
    {
        if (FoulManager.Instance == null || !FoulManager.CanCall) { timers.Clear(); return; }

        foreach (Goalkeeper gk in Goalkeeper.All)
        {
            if (gk == null || !gk.isActiveAndEnabled || !gk.IsGoalkeeping) continue;
            BallHandler keeper = gk.GetComponent<BallHandler>();
            if (keeper == null || !keeper.isActiveAndEnabled) continue;

            foreach (BallHandler a in BallHandler.All)
            {
                if (a == null || a.team == keeper.team || !a.isActiveAndEnabled || a.IsCapsized) continue;
                if (!FoulManager.IsPushing(a, keeper, minAlign)) continue;

                var key = (a, keeper);
                if (!timers.TryGetValue(key, out PushTimer pt))
                {
                    pt = new PushTimer();
                    timers[key] = pt;
                }
                pt.time += Time.fixedDeltaTime;
                pt.lastSeen = Time.time;

                if (debugLog) Debug.Log("Vartininkas: " + a.name + " stumia " + keeper.name + " " + pt.time.ToString("0.00") + " s");

                if (pt.time >= foulTime)
                {
                    timers.Clear();
                    FoulManager.Instance.Report(new FoulReport
                    {
                        offender = a,
                        victim = keeper,
                        spot = keeper.transform.position,
                        text = text,
                        card = false,
                        priority = priority
                    });
                    return;
                }
            }
        }

        remove.Clear();
        foreach (var kv in timers)
            if (Time.time - kv.Value.lastSeen > gapTolerance) remove.Add(kv.Key);
        foreach (var k in remove) timers.Remove(k);
    }
}