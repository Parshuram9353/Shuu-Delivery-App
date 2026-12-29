using System.Collections.Generic;
using UnityEngine;

namespace FoodDelivery.Editor
{
    /// <summary>
    /// Builds flat-shaded low-poly meshes with one submesh per material.
    /// Every face gets its own vertices/normals (faceted look). Winding is
    /// auto-corrected against an outward hint so faces always render outward.
    /// </summary>
    public class MeshBuilder
    {
        readonly List<Vector3> verts = new List<Vector3>();
        readonly List<Vector3> normals = new List<Vector3>();
        readonly List<Vector2> uvs = new List<Vector2>();
        readonly List<Material> materials = new List<Material>();
        readonly List<List<int>> triangles = new List<List<int>>();
        readonly Dictionary<Material, int> materialIndex = new Dictionary<Material, int>();

        public int TriangleCount { get; private set; }

        int SubmeshFor(Material mat)
        {
            if (mat == null) mat = Palette.Get("WallWhite");
            if (materialIndex.TryGetValue(mat, out int idx)) return idx;
            idx = materials.Count;
            materials.Add(mat);
            triangles.Add(new List<int>());
            materialIndex[mat] = idx;
            return idx;
        }

        void AddTri(Vector3 a, Vector3 b, Vector3 c, Material mat, Vector3 outwardHint)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            if (Vector3.Dot(n, outwardHint) < 0f)
            {
                var tmp = b; b = c; c = tmp;
                n = -n;
            }
            n = n.sqrMagnitude > 1e-8f ? n.normalized : Vector3.up;

            int start = verts.Count;
            verts.Add(a); verts.Add(b); verts.Add(c);
            normals.Add(n); normals.Add(n); normals.Add(n);
            uvs.Add(new Vector2(0f, 0f)); uvs.Add(new Vector2(1f, 0f)); uvs.Add(new Vector2(0.5f, 1f));
            var list = triangles[SubmeshFor(mat)];
            list.Add(start); list.Add(start + 1); list.Add(start + 2);
            TriangleCount++;
        }

        void AddFace(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Material mat, Vector3 outwardHint)
        {
            AddTri(a, b, c, mat, outwardHint);
            AddTri(a, c, d, mat, outwardHint);
        }

        // ---------- Primitives ----------

        public void AddBox(Vector3 center, Vector3 size, Material mat)
            => AddBox(center, size, Quaternion.identity, mat);

        public void AddBox(Vector3 center, Vector3 size, Quaternion rot, Material mat)
        {
            Vector3 h = size * 0.5f;
            Vector3 P(float x, float y, float z) => center + rot * new Vector3(x * h.x, y * h.y, z * h.z);

            // +Z / -Z
            AddFace(P(-1, -1, 1), P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1), mat, rot * Vector3.forward);
            AddFace(P(1, -1, -1), P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1), mat, rot * Vector3.back);
            // +X / -X
            AddFace(P(1, -1, 1), P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), mat, rot * Vector3.right);
            AddFace(P(-1, -1, -1), P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1), mat, rot * Vector3.left);
            // +Y / -Y
            AddFace(P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1), P(-1, 1, -1), mat, rot * Vector3.up);
            AddFace(P(-1, -1, -1), P(1, -1, -1), P(1, -1, 1), P(-1, -1, 1), mat, rot * Vector3.down);
        }

        /// <summary>Cylinder along local Y, centred at center.</summary>
        public void AddCylinder(Vector3 center, float radiusTop, float radiusBottom, float height, int sides, Material mat)
            => AddCylinder(center, radiusTop, radiusBottom, height, sides, Quaternion.identity, mat);

        public void AddCylinder(Vector3 center, float radiusTop, float radiusBottom, float height, int sides, Quaternion rot, Material mat)
        {
            sides = Mathf.Max(3, sides);
            float hy = height * 0.5f;
            Vector3 T(Vector3 p) => center + rot * p;
            Vector3 topC = T(new Vector3(0f, hy, 0f));
            Vector3 botC = T(new Vector3(0f, -hy, 0f));

            for (int i = 0; i < sides; i++)
            {
                float a0 = i * 2f * Mathf.PI / sides;
                float a1 = (i + 1) * 2f * Mathf.PI / sides;
                Vector3 b0 = T(new Vector3(Mathf.Cos(a0) * radiusBottom, -hy, Mathf.Sin(a0) * radiusBottom));
                Vector3 b1 = T(new Vector3(Mathf.Cos(a1) * radiusBottom, -hy, Mathf.Sin(a1) * radiusBottom));
                Vector3 t0 = T(new Vector3(Mathf.Cos(a0) * radiusTop, hy, Mathf.Sin(a0) * radiusTop));
                Vector3 t1 = T(new Vector3(Mathf.Cos(a1) * radiusTop, hy, Mathf.Sin(a1) * radiusTop));

                Vector3 mid = (b0 + b1 + t0 + t1) * 0.25f;
                Vector3 radial = mid - (topC + botC) * 0.5f;
                AddFace(b0, b1, t1, t0, mat, radial);
                if (radiusTop > 0.001f) AddTri(topC, t1, t0, mat, rot * Vector3.up);
                if (radiusBottom > 0.001f) AddTri(botC, b0, b1, mat, rot * Vector3.down);
            }
        }

        /// <summary>Faceted UV sphere.</summary>
        public void AddSphere(Vector3 center, float radius, int rings, int segments, Material mat)
        {
            rings = Mathf.Max(2, rings);
            segments = Mathf.Max(3, segments);
            Vector3 P(int ring, int seg)
            {
                float theta = ring * Mathf.PI / rings;
                float phi = seg * 2f * Mathf.PI / segments;
                return center + new Vector3(
                    Mathf.Sin(theta) * Mathf.Cos(phi),
                    Mathf.Cos(theta),
                    Mathf.Sin(theta) * Mathf.Sin(phi)) * radius;
            }

            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < segments; s++)
                {
                    Vector3 a = P(r, s), b = P(r, s + 1), c = P(r + 1, s + 1), d = P(r + 1, s);
                    Vector3 faceCenter = (a + b + c + d) * 0.25f;
                    Vector3 hint = faceCenter - center;
                    if (r == 0) AddTri(a, c, d, mat, hint);
                    else if (r == rings - 1) AddTri(a, b, c, mat, hint);
                    else AddFace(a, b, c, d, mat, hint);
                }
            }
        }

        /// <summary>Single quad facing 'normal'. Optionally double-sided.</summary>
        public void AddQuad(Vector3 center, Vector3 normal, Vector3 up, float width, float height, Material mat, bool doubleSided = false)
        {
            normal = normal.normalized;
            up = (up - normal * Vector3.Dot(up, normal)).normalized;
            Vector3 right = Vector3.Cross(up, normal);
            Vector3 u = right * (width * 0.5f);
            Vector3 v = up * (height * 0.5f);
            AddFace(center - u - v, center + u - v, center + u + v, center - u + v, mat, normal);
            if (doubleSided)
                AddFace(center + u - v, center - u - v, center - u + v, center + u + v, mat, -normal);
        }

        /// <summary>Triangular prism (roof): ridge runs along X at the top.</summary>
        public void AddPrism(Vector3 center, float width, float depth, float height, Material mat)
        {
            float hw = width * 0.5f, hd = depth * 0.5f;
            Vector3 bl0 = center + new Vector3(-hw, 0f, -hd);
            Vector3 bl1 = center + new Vector3(hw, 0f, -hd);
            Vector3 br0 = center + new Vector3(-hw, 0f, hd);
            Vector3 br1 = center + new Vector3(hw, 0f, hd);
            Vector3 r0 = center + new Vector3(-hw, height, 0f);
            Vector3 r1 = center + new Vector3(hw, height, 0f);

            AddFace(br0, br1, r1, r0, mat, new Vector3(0f, 0.6f, 1f));   // front slope
            AddFace(bl1, bl0, r0, r1, mat, new Vector3(0f, 0.6f, -1f));  // back slope
            AddTri(bl0, br0, r0, mat, Vector3.left);                     // left gable
            AddTri(br1, bl1, r1, mat, Vector3.right);                    // right gable
            AddFace(bl0, bl1, br1, br0, mat, Vector3.down);              // bottom
        }

        public void AddPyramid(Vector3 baseCenter, float width, float depth, float height, Material mat)
        {
            float hw = width * 0.5f, hd = depth * 0.5f;
            Vector3 a = baseCenter + new Vector3(-hw, 0f, -hd);
            Vector3 b = baseCenter + new Vector3(hw, 0f, -hd);
            Vector3 c = baseCenter + new Vector3(hw, 0f, hd);
            Vector3 d = baseCenter + new Vector3(-hw, 0f, hd);
            Vector3 apex = baseCenter + Vector3.up * height;
            AddTri(a, b, apex, mat, new Vector3(0f, 0.5f, -1f));
            AddTri(b, c, apex, mat, new Vector3(1f, 0.5f, 0f));
            AddTri(c, d, apex, mat, new Vector3(0f, 0.5f, 1f));
            AddTri(d, a, apex, mat, new Vector3(-1f, 0.5f, 0f));
            AddFace(a, d, c, b, mat, Vector3.down);
        }

        // ---------- Output ----------

        public Mesh Build(string name)
        {
            var mesh = new Mesh { name = name };
            if (verts.Count > 65000)
                mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.subMeshCount = materials.Count;
            for (int i = 0; i < materials.Count; i++)
                mesh.SetTriangles(triangles[i], i);
            mesh.RecalculateBounds();
            return mesh;
        }

        public Material[] Materials => materials.ToArray();
    }
}
