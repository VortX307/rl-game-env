using UnityEngine;

public class TrackPath : MonoBehaviour
{
    [Header("Track Centerline")]
    [SerializeField] private Transform[] centerlinePoints;
    [SerializeField] private bool closedLoop = true;
    [SerializeField] private int localSearchRadius = 8;

    private Vector3[] points;
    private float[] segmentLengths;
    private float[] cumulativeDistances;

    private int segmentCount;
    private float totalLength;

    public bool IsReady => points != null && totalLength > 0f;
    public float TotalLength => totalLength;

    private void Awake()
    {
        BuildPath();
    }

    private void BuildPath()
    {
        if (centerlinePoints == null ||
            centerlinePoints.Length < (closedLoop ? 3 : 2))
        {
            Debug.LogError("TrackPath: Not enough centerline points.");
            return;
        }

        points = new Vector3[centerlinePoints.Length];

        for (int i = 0; i < centerlinePoints.Length; i++)
        {
            if (centerlinePoints[i] == null)
            {
                Debug.LogError($"TrackPath: Waypoint {i} is missing.");
                points = null;
                return;
            }

            Vector3 position = centerlinePoints[i].position;
            points[i] = new Vector3(position.x, 0f, position.z);
        }

        segmentCount = closedLoop
            ? points.Length
            : points.Length - 1;

        segmentLengths = new float[segmentCount];
        cumulativeDistances = new float[segmentCount + 1];

        totalLength = 0f;

        for (int i = 0; i < segmentCount; i++)
        {
            int next = (i + 1) % points.Length;

            segmentLengths[i] =
                Vector3.Distance(points[i], points[next]);

            totalLength += segmentLengths[i];
            cumulativeDistances[i + 1] = totalLength;
        }

        if (totalLength <= 0f)
        {
            Debug.LogError("TrackPath: Invalid track length.");
        }
    }

    public bool TryGetMetrics(
        Vector3 carPosition,
        Vector3 carForward,
        ref int lastSegmentIndex,
        out float splineDistance,
        out float trackProgress,
        out float headingError)
    {
        splineDistance = 0f;
        trackProgress = 0f;
        headingError = 0f;

        if (!IsReady)
            return false;

        Vector3 position = new Vector3(
            carPosition.x,
            0f,
            carPosition.z
        );

        float bestDistanceSquared = float.MaxValue;
        int bestSegment = -1;
        Vector3 bestTangent = Vector3.zero;

        if (lastSegmentIndex >= 0 && lastSegmentIndex < segmentCount)
        {
            for (int offset = -localSearchRadius;
                 offset <= localSearchRadius;
                 offset++)
            {
                int candidate = lastSegmentIndex + offset;

                if (closedLoop)
                {
                    candidate = (candidate % segmentCount + segmentCount)
                        % segmentCount;
                }
                else if (candidate < 0 || candidate >= segmentCount)
                {
                    continue;
                }

                CheckSegment(
                    candidate,
                    position,
                    ref bestDistanceSquared,
                    ref bestSegment,
                    ref splineDistance,
                    ref bestTangent
                );
            }
        }

        if (bestSegment < 0 || bestDistanceSquared > 25f)
        {
            bestDistanceSquared = float.MaxValue;
            bestSegment = -1;
            splineDistance = 0f;
            bestTangent = Vector3.zero;

            for (int i = 0; i < segmentCount; i++)
            {
                CheckSegment(
                    i,
                    position,
                    ref bestDistanceSquared,
                    ref bestSegment,
                    ref splineDistance,
                    ref bestTangent
                );
            }
        }

        if (bestSegment < 0)
            return false;

        lastSegmentIndex = bestSegment;

        if (closedLoop && splineDistance >= totalLength)
            splineDistance = 0f;

        trackProgress = Mathf.Clamp01(splineDistance / totalLength);

        Vector3 flatForward =
            Vector3.ProjectOnPlane(carForward, Vector3.up).normalized;

        if (flatForward.sqrMagnitude > 0.001f)
        {
            headingError = Vector3.SignedAngle(
                flatForward,
                bestTangent,
                Vector3.up
            );
        }

        return true;
    }

    private void CheckSegment(
        int index,
        Vector3 position,
        ref float bestDistanceSquared,
        ref int bestSegment,
        ref float bestSplineDistance,
        ref Vector3 bestTangent)
    {
        int next = (index + 1) % points.Length;

        Vector3 a = points[index];
        Vector3 b = points[next];

        Vector3 segment = b - a;
        float segmentLengthSquared = segment.sqrMagnitude;

        if (segmentLengthSquared < 0.000001f)
            return;

        float t = Mathf.Clamp01(
            Vector3.Dot(position - a, segment) /
            segmentLengthSquared
        );

        Vector3 closestPoint = a + segment * t;

        float distanceSquared =
            (position - closestPoint).sqrMagnitude;

        if (distanceSquared < bestDistanceSquared)
        {
            bestDistanceSquared = distanceSquared;
            bestSegment = index;

            bestSplineDistance =
                cumulativeDistances[index] +
                t * segmentLengths[index];

            bestTangent = segment.normalized;
        }
    }
}
