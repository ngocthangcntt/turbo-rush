using UnityEngine;

/// <summary>Theo dõi tiến độ của 1 tay đua: checkpoint, vòng, thời gian, respawn, đi ngược chiều.</summary>
public class RacerProgress : MonoBehaviour
{
    public string racerName = "Racer";
    public bool isPlayer;

    public int lapsCompleted;
    public int nextCheckpoint = 1;
    public int checkpointsPassed;
    public bool finished;
    public float finishTime, bestLap, lastLapTime, lapStartTime;
    public float DistToNext { get; private set; }
    public bool wrongWay { get; private set; }
    public float Score { get { return checkpointsPassed * 10000f - DistToNext; } }

    CarController car;
    Vector3 respawnPos; Quaternion respawnRot;
    float flipTimer;

    public void Initialize(string n, bool player)
    {
        racerName = n; isPlayer = player;
        car = GetComponent<CarController>();
        respawnPos = transform.position + Vector3.up * 0.3f;
        respawnRot = transform.rotation;
    }

    public void OnCheckpoint(Checkpoint cp)
    {
        var rm = RaceManager.Instance;
        if (finished || rm == null || rm.State != RaceState.Racing) return;
        if (cp.index != nextCheckpoint) return;

        checkpointsPassed++;
        respawnPos = cp.transform.position; respawnRot = cp.transform.rotation;
        nextCheckpoint = (nextCheckpoint + 1) % rm.checkpoints.Length;

        if (cp.index == 0)
        {
            lapsCompleted++;
            lastLapTime = rm.RaceTime - lapStartTime;
            lapStartTime = rm.RaceTime;
            if (bestLap <= 0f || lastLapTime < bestLap) bestLap = lastLapTime;
            rm.NotifyLap(this);
            if (lapsCompleted >= rm.totalLaps) Finish(rm);
        }
    }

    void Finish(RaceManager rm)
    {
        finished = true;
        finishTime = rm.RaceTime;
        rm.RacerFinished(this);
        if (isPlayer && car != null)
        {
            // Sau khi về đích, xe người chơi tự lái tiếp bằng AI
            car.isPlayerControlled = false;
            var ai = GetComponent<AIDriver>();
            if (ai == null) ai = gameObject.AddComponent<AIDriver>();
            ai.circuit = rm.circuit; ai.skill = 0.8f; ai.laneOffset = 0f; ai.useNitro = false;
            ai.enabled = true;
        }
    }

    void Update()
    {
        var rm = RaceManager.Instance;
        if (rm == null || rm.checkpoints == null || rm.checkpoints.Length == 0 || car == null) return;
        Vector3 toNext = rm.checkpoints[nextCheckpoint].transform.position - transform.position;
        DistToNext = toNext.magnitude;
        if (rm.State != RaceState.Racing) { wrongWay = false; return; }

        toNext.y = 0f;
        Vector3 v = car.Velocity; v.y = 0f;
        wrongWay = car.SpeedKmh > 15f && v.sqrMagnitude > 1f && Vector3.Dot(v.normalized, toNext.normalized) < -0.4f;

        // Lật xe -> tự respawn; phím R -> respawn thủ công
        if (Vector3.Dot(transform.up, Vector3.up) < 0.35f && car.SpeedKmh < 15f) flipTimer += Time.deltaTime; else flipTimer = 0f;
        if (flipTimer > 2.5f || (isPlayer && car.isPlayerControlled && Input.GetKeyDown(KeyCode.R))) Respawn();
    }

    public void Respawn()
    {
        flipTimer = 0f;
        if (car != null) car.ResetTo(respawnPos + Vector3.up * 0.6f, respawnRot);
    }
}
