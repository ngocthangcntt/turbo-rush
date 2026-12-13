using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum RaceState { Waiting, Countdown, Racing, Finished }

/// <summary>Quản lý cuộc đua: đếm ngược, thời gian, xếp hạng, kết quả, kỷ lục vòng.</summary>
public class RaceManager : MonoBehaviour
{
    public static RaceManager Instance;

    public int totalLaps = 3;
    public int trackIndex;
    public WaypointCircuit circuit;
    public Checkpoint[] checkpoints;

    public RaceState State { get; private set; }
    public float RaceTime { get; private set; }
    public float CountdownValue { get; private set; }
    public float GoTimer { get; private set; }

    public List<RacerProgress> racers = new List<RacerProgress>();
    public List<RacerProgress> ranking = new List<RacerProgress>();
    public List<RacerProgress> finishOrder = new List<RacerProgress>();
    public RacerProgress player;

    public event System.Action<RacerProgress> LapCompletedEvent;
    public event System.Action<RacerProgress> RacerFinishedEvent;

    void Awake() { Instance = this; State = RaceState.Waiting; }
    void OnDestroy() { if (Instance == this) Instance = null; }

    public void Register(RacerProgress r)
    {
        racers.Add(r); ranking.Add(r);
        if (r.isPlayer) player = r;
    }

    public void StartRace() { StartCoroutine(CountdownRoutine()); }

    IEnumerator CountdownRoutine()
    {
        State = RaceState.Countdown;
        foreach (var r in racers) r.GetComponent<CarController>().canDrive = false;
        float t = 4.5f;                       // 1.5s cho xe ổn định + đếm 3-2-1
        while (t > 0f) { CountdownValue = t; t -= Time.deltaTime; yield return null; }
        CountdownValue = 0f;
        RaceTime = 0f; GoTimer = 1.2f;
        State = RaceState.Racing;
        foreach (var r in racers) { r.GetComponent<CarController>().canDrive = true; r.lapStartTime = 0f; }
    }

    void Update()
    {
        if (State == RaceState.Racing || State == RaceState.Finished) RaceTime += Time.deltaTime;
        if (GoTimer > 0f) GoTimer -= Time.deltaTime;
        ranking.Sort(Compare);
    }

    static int Compare(RacerProgress a, RacerProgress b)
    {
        if (a.finished && b.finished) return a.finishTime.CompareTo(b.finishTime);
        if (a.finished) return -1;
        if (b.finished) return 1;
        return b.Score.CompareTo(a.Score);
    }

    public int GetPosition(RacerProgress r) { return ranking.IndexOf(r) + 1; }

    public void NotifyLap(RacerProgress r)
    {
        if (r.isPlayer)
        {
            float best = GameSettings.GetBestLap(trackIndex);
            if (best <= 0f || r.lastLapTime < best) GameSettings.SetBestLap(trackIndex, r.lastLapTime);
        }
        if (LapCompletedEvent != null) LapCompletedEvent(r);
    }

    public void RacerFinished(RacerProgress r)
    {
        finishOrder.Add(r);
        if (r.isPlayer) State = RaceState.Finished;
        if (RacerFinishedEvent != null) RacerFinishedEvent(r);
    }
}
