using UnityEngine;

public static class MatchSimulator
{
    public static float baseGoals = 2.6f;
    public static float ratingScale = 30f;
    public static float overtimeScale = 15f;

    public static void Play(MatchRecord m)
    {
        float diff = (Countries.Rating(m.home) - Countries.Rating(m.away)) / ratingScale;
        m.homeGoals = Poisson(baseGoals * Mathf.Exp(diff * 0.5f));
        m.awayGoals = Poisson(baseGoals * Mathf.Exp(-diff * 0.5f));
        m.overtime = false;
        if (m.knockout && m.homeGoals == m.awayGoals) ResolveOvertime(m);
        m.played = true;
    }

    public static void ResolveOvertime(MatchRecord m)
    {
        float diff = Countries.Rating(m.home) - Countries.Rating(m.away);
        float homeChance = 1f / (1f + Mathf.Exp(-diff / overtimeScale));
        if (Random.value < homeChance) m.homeGoals++;
        else m.awayGoals++;
        m.overtime = true;
    }

    static int Poisson(float lambda)
    {
        float limit = Mathf.Exp(-lambda);
        float p = 1f;
        int k = 0;
        do
        {
            k++;
            p *= Random.value;
        }
        while (p > limit && k < 30);
        return k - 1;
    }
}