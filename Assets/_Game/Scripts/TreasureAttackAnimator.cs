using UnityEngine;

public sealed class TreasureAttackAnimator : MonoBehaviour
{
    Transform shovelPivot;
    Vector3 gripHomePosition;
    float remaining, duration, arcDegrees, facingAngle, idleOffset;

    void Awake()
    {
        shovelPivot = transform.Find("ShovelPivot");
        if (shovelPivot != null)
        {
            idleOffset = shovelPivot.localEulerAngles.z;
            gripHomePosition = shovelPivot.localPosition;
        }
    }

    public void Play(float seconds, float sweepDegrees, float angle)
    {
        if (shovelPivot == null) return;
        duration = Mathf.Max(0.01f, seconds);
        arcDegrees = sweepDegrees;
        facingAngle = angle;
        float side = Mathf.Cos(angle * Mathf.Deg2Rad) < -0.1f ? -1f : 1f;
        shovelPivot.localPosition = new Vector3(Mathf.Abs(gripHomePosition.x) * side, gripHomePosition.y, gripHomePosition.z);
        remaining = duration;
    }

    void Update()
    {
        if (shovelPivot == null || remaining <= 0f) return;
        remaining = Mathf.Max(0f, remaining - Time.deltaTime);
        float progress = 1f - remaining / duration;
        float swing = Mathf.Lerp(-arcDegrees * 0.5f, arcDegrees * 0.5f, Mathf.SmoothStep(0f, 1f, progress));
        shovelPivot.localRotation = Quaternion.Euler(0f, 0f, facingAngle + idleOffset + swing);
        if (remaining <= 0f)
            shovelPivot.localRotation = Quaternion.Euler(0f, 0f, facingAngle + idleOffset);
    }
}
