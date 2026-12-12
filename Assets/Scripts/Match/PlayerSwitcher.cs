using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
public class PlayerSwitcher : MonoBehaviour
{
    [Header("Komanda")]
    public TeamSide team = TeamSide.A;
    public List<BallHandler> players = new List<BallHandler>();
    public int startIndex = 0;

    [Header("Keitimas")]
    public bool switchOnCatch = true;
    public bool blockWhileHolding = true; 

    [Header("Nuorodos")]
    public CameraFollow cameraFollow;
    public Transform marker;
    public Vector2 markerOffset = Vector2.zero;

    public BallHandler Current { get; private set; }
    public bool Locked { get; set; }
    int index;

    void OnEnable()
    {
        Ball.Caught += OnBallCaught;
    }

    void OnDisable()
    {
        Ball.Caught -= OnBallCaught;
    }

    void Start()
    {
        players.RemoveAll(p => p == null);
        if (players.Count == 0) return;
        Select(Mathf.Clamp(startIndex, 0, players.Count - 1));
    }

    void Update()
    {
        if (Locked || PauseMenu.IsPaused || players.Count < 2) return;

        Keyboard kb = Keyboard.current;
        if (kb != null && kb.tabKey.wasPressedThisFrame)
            Next();
    }

    void LateUpdate()
    {
        if (marker != null && Current != null)
            marker.position = (Vector2)Current.transform.position + markerOffset;
    }

    public void Next()
    {
        if (blockWhileHolding && Current != null && Current.HasBall) return;

        for (int k = 1; k <= players.Count; k++)
        {
            int i = (index + k) % players.Count;
            if (players[i] != null && players[i].isActiveAndEnabled)
            {
                Select(i);
                return;
            }
        }
    }

    public void Replace(BallHandler outgoing, BallHandler incoming)
    {
        int i = players.IndexOf(outgoing);
        if (i < 0) return;

        players[i] = incoming;
        SetControlled(incoming, Current == outgoing);
        if (Current == outgoing) Select(i);
    }

    void OnBallCaught(BallHandler handler)
    {
        if (!switchOnCatch || handler.team != team || handler == Current) return;

        int i = players.IndexOf(handler);
        if (i >= 0) Select(i);
    }

    public void Select(int i)
    {
        index = i;
        Current = players[i];

        foreach (BallHandler p in players)
            SetControlled(p, p == Current);

        if (cameraFollow != null) cameraFollow.target = Current.transform;
    }

    static void SetControlled(BallHandler player, bool controlled)
    {
        player.playerControlled = controlled;

        KayakController kayak = player.GetComponent<KayakController>();
        if (kayak != null)
        {
            kayak.playerControlled = controlled;
            if (!controlled) kayak.SetAIInput(0f, 0f);
        }
    }
}