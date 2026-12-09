using UnityEngine;

public enum HitSource
{
    Melee,
    Thrown,
    Parried
}

public struct HitInfo
{
    public float damage;
    public Vector3 point;
    public Vector3 direction;
    public HitSource source;
}

public interface IHittable
{
    void OnHit(HitInfo hit);
}