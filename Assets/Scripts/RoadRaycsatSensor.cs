
using UnityEngine;

public class RoadRaycastSensor : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform sensorOrigin;
    [SerializeField] private LayerMask roadLayer;
    [SerializeField] private WheelCollider frontLeft;
    [SerializeField] private WheelCollider frontRight;
    [SerializeField] private WheelCollider backLeft;
    [SerializeField] private WheelCollider backRight;

    [Header("Raycast Settings")]
    [SerializeField] private float rayStartHeight = 5f;
    [SerializeField] private float verticalRayLength = 10f;
    [SerializeField] private float sampleStep = 0.5f;
    [SerializeField] private int refinementIterations = 5;

    private int raycastCount;
    private float raycastLength;
    private float[] readings;

    public bool IsOnRoad { get; private set; }

    public void Initialize(int count, float length)
    {
        raycastCount = count;
        raycastLength = length;
        readings = new float[raycastCount];
    }

    public float[] GetReadings()
    {
        if (sensorOrigin == null || readings == null)
        {
            IsOnRoad = false;
            return new float[0];
        }

        IsOnRoad =
            CheckWheel(frontLeft) &&
            CheckWheel(frontRight) &&
            CheckWheel(backLeft) &&
            CheckWheel(backRight);

        Vector3 forward = sensorOrigin.forward;
        forward.y = 0f;
        forward.Normalize();

        for (int i = 0; i < raycastCount; i++)
        {
            float angle = i * (360f / raycastCount);

            Vector3 direction =
                Quaternion.AngleAxis(angle, Vector3.up) * forward;

            readings[i] = DetectEdge(direction);
        }

        return readings;
    }

    private bool CheckWheel(WheelCollider wheel)
    {
        if (wheel == null)
            return false;

        return CheckRoadAtPosition(wheel.transform.position);
    }

    private float DetectEdge(Vector3 direction)
    {
        if (!CheckRoadAtPosition(sensorOrigin.position))
            return 0f;

        float lastRoadDistance = 0f;

        while (lastRoadDistance < raycastLength)
        {
            float nextDistance = Mathf.Min(
                lastRoadDistance + sampleStep,
                raycastLength
            );

            Vector3 samplePosition =
                sensorOrigin.position + direction * nextDistance;

            if (!CheckRoadAtPosition(samplePosition))
            {
                float edgeDistance = RefineEdge(
                    direction,
                    lastRoadDistance,
                    nextDistance
                );

                return Mathf.Clamp01(edgeDistance / raycastLength);
            }

            lastRoadDistance = nextDistance;
        }

        return 1f;
    }

    private float RefineEdge(Vector3 direction, float low, float high)
    {
        for (int i = 0; i < refinementIterations; i++)
        {
            float mid = (low + high) * 0.5f;

            Vector3 samplePosition =
                sensorOrigin.position + direction * mid;

            if (CheckRoadAtPosition(samplePosition))
                low = mid;
            else
                high = mid;
        }

        return (low + high) * 0.5f;
    }

    private bool CheckRoadAtPosition(Vector3 position)
    {
        Vector3 rayOrigin = position + Vector3.up * rayStartHeight;

        return Physics.Raycast(
            rayOrigin,
            Vector3.down,
            verticalRayLength,
            roadLayer,
            QueryTriggerInteraction.Ignore
        );
    }
}
