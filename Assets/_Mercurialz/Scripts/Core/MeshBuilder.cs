using System.Collections.Generic;
using UnityEngine;

namespace Mercurialz
{
    /// <summary>Small vertex-coloured low-poly mesh composer. Everything in the game shares one material.</summary>
    public sealed class MeshBuilder
    {
        readonly List<Vector3> _v = new List<Vector3>(512);
        readonly List<Vector3> _n = new List<Vector3>(512);
        readonly List<Color32> _c = new List<Color32>(512);
        readonly List<int> _t = new List<int>(1024);

        public int VertexCount => _v.Count;

        public MeshBuilder Box(Vector3 center, Vector3 size, Color32 color, Quaternion? rot = null, float topScale = 1f)
        {
            var q = rot ?? Quaternion.identity;
            var h = size * 0.5f;
            var p = new Vector3[8];
            for (int i = 0; i < 8; i++)
            {
                float y = (i & 2) != 0 ? 1 : -1;
                float s = y > 0 ? topScale : 1f;
                p[i] = center + q * new Vector3(((i & 1) != 0 ? 1 : -1) * h.x * s, y * h.y, ((i & 4) != 0 ? 1 : -1) * h.z * s);
            }
            var dark = Palette.Shade(color, 0.82f);
            Quad(p[2], p[6], p[7], p[3], color, color);
            Quad(p[0], p[1], p[5], p[4], dark, dark);
            Quad(p[0], p[2], p[3], p[1], dark, color);
            Quad(p[5], p[7], p[6], p[4], dark, color);
            Quad(p[4], p[6], p[2], p[0], dark, color);
            Quad(p[1], p[3], p[7], p[5], dark, color);
            return this;
        }

        /// <summary>a,d are the lower edge and b,c the upper edge, so the fake occlusion gradient runs upward.</summary>
        public MeshBuilder Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color32 low, Color32 high)
        {
            int i = _v.Count;
            var n = Vector3.Cross(b - a, c - a).normalized;
            _v.Add(a); _v.Add(b); _v.Add(c); _v.Add(d);
            _c.Add(low); _c.Add(high); _c.Add(high); _c.Add(low);
            for (int k = 0; k < 4; k++) _n.Add(n);
            _t.Add(i); _t.Add(i + 1); _t.Add(i + 2);
            _t.Add(i); _t.Add(i + 2); _t.Add(i + 3);
            return this;
        }

        public MeshBuilder Sphere(Vector3 center, Vector3 radius, Color32 color, int seg = 12, int rings = 8, float from = 0f, float to = 1f, Quaternion? rot = null)
        {
            var q = rot ?? Quaternion.identity;
            int start = _v.Count;
            for (int r = 0; r <= rings; r++)
            {
                float phi = Mathf.PI * Mathf.Lerp(from, to, r / (float)rings);
                float y = Mathf.Cos(phi), s = Mathf.Sin(phi);
                var col = Palette.Shade(color, Mathf.Lerp(0.86f, 1f, (y + 1) * 0.5f));
                for (int i = 0; i <= seg; i++)
                {
                    float th = Mathf.PI * 2f * i / seg;
                    var d = new Vector3(Mathf.Cos(th) * s, y, Mathf.Sin(th) * s);
                    _v.Add(center + q * Vector3.Scale(d, radius));
                    _n.Add((q * new Vector3(d.x / radius.x, d.y / radius.y, d.z / radius.z)).normalized);
                    _c.Add(col);
                }
            }
            Grid(start, seg, rings);
            return this;
        }

        public MeshBuilder Cylinder(Vector3 bottom, float r0, float r1, float height, Color32 color, int seg = 10, Quaternion? rot = null, bool caps = true)
        {
            var q = rot ?? Quaternion.identity;
            int start = _v.Count;
            float slope = (r0 - r1) / Mathf.Max(0.0001f, height);
            for (int r = 0; r <= 1; r++)
                for (int i = 0; i <= seg; i++)
                {
                    float th = Mathf.PI * 2f * i / seg;
                    var d = new Vector3(Mathf.Cos(th), 0, Mathf.Sin(th));
                    // Row 0 is the top so winding matches Sphere.
                    _v.Add(bottom + q * (d * (r == 0 ? r1 : r0) + Vector3.up * (r == 0 ? height : 0)));
                    _n.Add((q * new Vector3(d.x, slope, d.z)).normalized);
                    _c.Add(r == 0 ? color : Palette.Shade(color, 0.82f));
                }
            Grid(start, seg, 1);
            if (caps)
            {
                if (r1 > 0.001f) Disc(bottom + q * (Vector3.up * height), r1, color, seg, q, true);
                if (r0 > 0.001f) Disc(bottom, r0, Palette.Shade(color, 0.7f), seg, q, false);
            }
            return this;
        }

        public MeshBuilder Disc(Vector3 center, float radius, Color32 color, int seg = 16, Quaternion? rot = null, bool up = true)
        {
            var q = rot ?? Quaternion.identity;
            int start = _v.Count;
            var n = q * (up ? Vector3.up : Vector3.down);
            _v.Add(center); _n.Add(n); _c.Add(color);
            for (int i = 0; i <= seg; i++)
            {
                float th = Mathf.PI * 2f * i / seg;
                _v.Add(center + q * new Vector3(Mathf.Cos(th) * radius, 0, Mathf.Sin(th) * radius));
                _n.Add(n); _c.Add(color);
            }
            for (int i = 0; i < seg; i++)
            {
                _t.Add(start);
                if (up) { _t.Add(start + i + 2); _t.Add(start + i + 1); }
                else { _t.Add(start + i + 1); _t.Add(start + i + 2); }
            }
            return this;
        }

        void Grid(int start, int seg, int rings)
        {
            int w = seg + 1;
            for (int r = 0; r < rings; r++)
                for (int i = 0; i < seg; i++)
                {
                    int a = start + r * w + i, b = a + 1, c = a + w, d = c + 1;
                    _t.Add(a); _t.Add(b); _t.Add(c);
                    _t.Add(b); _t.Add(d); _t.Add(c);
                }
        }

        public Mesh Build(string name)
        {
            var m = new Mesh { name = name };
            if (_v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(_v);
            m.SetNormals(_n);
            m.SetColors(_c);
            m.SetTriangles(_t, 0);
            m.RecalculateBounds();
            return m;
        }
    }
}
