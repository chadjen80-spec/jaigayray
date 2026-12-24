using System;
using UnityEngine;

namespace Mercurialz
{
    public sealed class ZoneMarker : MonoBehaviour
    {
        public ZoneId id;
        public Vector2 size = new Vector2(20, 20);
        public Color color = Color.white;
        public Transform[] points = Array.Empty<Transform>();
        public Transform[] evidencePoints = Array.Empty<Transform>();

        public string NameKey => "zone." + id;
        public Vector3 RandomPoint(System.Random r) => points[r.Next(points.Length)].position;
        public bool Contains(Vector3 p)
        {
            var c = transform.position;
            return Mathf.Abs(p.x - c.x) <= size.x * 0.5f && Mathf.Abs(p.z - c.z) <= size.y * 0.5f;
        }
    }
}
