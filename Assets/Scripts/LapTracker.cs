
using UnityEngine;

public class LapTracker : MonoBehaviour
{
    private Transform startLine;
    private Transform bufferGate;

    private float previousStartSide;
    private float previousBufferSide;

    private bool initialized;
    private bool bufferCrossed;

    public int LapCount { get; private set; }
    public bool FinishedLap { get; private set; }

    public void Initialize(Transform start, Transform buffer)
    {
        startLine = start;
        bufferGate = buffer;

        LapCount = 0;
        FinishedLap = false;
        bufferCrossed = false;

        if (startLine == null || bufferGate == null)
        {
            Debug.LogError("LapTracker: StartLine or BufferGate is missing.");
            initialized = false;
            return;
        }

        previousStartSide = GetSide(startLine, transform.position);
        previousBufferSide = GetSide(bufferGate, transform.position);

        initialized = true;
    }

    public bool UpdateLap()
    {
        FinishedLap = false;

        if (!initialized)
            return false;

        float currentStartSide =
            GetSide(startLine, transform.position);

        float currentBufferSide =
            GetSide(bufferGate, transform.position);

        bool crossedBuffer =
            previousBufferSide < 0f && currentBufferSide >= 0f;

        bool crossedStart =
            previousStartSide < 0f && currentStartSide >= 0f;

        if (crossedBuffer)
            bufferCrossed = true;

        if (crossedStart && bufferCrossed)
        {
            LapCount++;
            FinishedLap = true;
            bufferCrossed = false;
        }

        previousStartSide = currentStartSide;
        previousBufferSide = currentBufferSide;

        return FinishedLap;
    }

    private float GetSide(Transform gate, Vector3 position)
    {
        Vector3 normal =
            Vector3.ProjectOnPlane(gate.forward, Vector3.up).normalized;

        return Vector3.Dot(position - gate.position, normal);
    }
}
