using System;
using System.Runtime.InteropServices.WindowsRuntime;
using UnityEngine;

public class RoadDetector : MonoBehaviour
{
    [SerializeField] WheelCollider frontLeft;
    [SerializeField] WheelCollider frontRight;
    [SerializeField] WheelCollider backLeft;
    [SerializeField] WheelCollider backRight;

    [SerializeField] private LayerMask roadMask;

    [SerializeField] private float raycastLength = 1f;

    public bool IsOnRoad()
    {
        //at leat one of four tires in contact
        return Physics.Raycast(frontLeft.transform.position, Vector3.down, raycastLength, roadMask) || Physics.Raycast(backLeft.transform.position, Vector3.down, raycastLength, roadMask) || Physics.Raycast(frontRight.transform.position, Vector3.down, raycastLength, roadMask) || Physics.Raycast(backRight.transform.position, Vector3.down, raycastLength, roadMask);
    }
}
