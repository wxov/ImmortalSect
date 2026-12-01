using System.Collections.Generic;
using UnityEngine;
using ImmortalSect.Game.Components;

namespace ImmortalSect.Presentation.Scene
{
    /// <summary>
    /// 六边形几何换算：轴向坐标(q,r) ↔ 世界坐标（尖顶朝上，Pointy-top）。
    /// 相邻六边形中心间距固定为 2 单位（与 KayKit 地形块尺寸一致）。
    /// Size = 中心到顶点 = 2/√3；Width = 相邻中心间距 = √3·Size = 2。
    /// </summary>
    public static class HexGeometry
    {
        public static readonly float Size = 2f / Mathf.Sqrt(3f);   // 中心到顶点（≈1.1547）
        public static readonly float Width = Mathf.Sqrt(3f) * Size; // 相邻中心间距 = 2
        public static readonly float Height = 2f * Size;            // 对顶距 = 2·Size

        /// <summary>尖顶六边形轴向坐标 → 世界坐标。</summary>
        public static Vector3 ToWorld(HexPos p, float elevation = 0f)
        {
            float x = Width * (p.Q + p.R * 0.5f);
            float z = 1.5f * Size * p.R;
            return new Vector3(x, elevation, z);
        }

        /// <summary>世界坐标 → 最近的轴向六边形（拾取用，尖顶 pointy-top）。</summary>
        public static HexPos FromWorld(Vector3 world)
        {
            // 尖顶 axial 反算：q = (√3/3·x − 1/3·z)/size，r = (2/3·z)/size
            float q = (Mathf.Sqrt(3f) / 3f * world.x - 1f / 3f * world.z) / Size;
            float r = (2f / 3f * world.z) / Size;
            return CubeRound(q, -q - r, r);
        }

        /// <summary>六个顶点的世界坐标（用于 mesh，逆时针）。</summary>
        public static Vector3[] Corners(HexPos p, float elevation)
        {
            var c = ToWorld(p, elevation);
            var corners = new Vector3[6];
            for (int i = 0; i < 6; i++)
            {
                float angle = 60f * i - 30f; // 尖顶
                corners[i] = c + new Vector3(Size * Mathf.Cos(angle * Mathf.Deg2Rad), 0f, Size * Mathf.Sin(angle * Mathf.Deg2Rad));
            }
            return corners;
        }

        /// <summary>共享的扁平六边形 mesh（双面，供地图渲染/回退），半径 = Size。</summary>
        public static Mesh CreateFlatHexMesh()
        {
            var verts = new List<Vector3> { Vector3.zero };
            for (int i = 0; i < 6; i++)
            {
                float angle = 60f * i - 30f;
                verts.Add(new Vector3(Size * Mathf.Cos(angle * Mathf.Deg2Rad), 0f, Size * Mathf.Sin(angle * Mathf.Deg2Rad)));
            }
            var tris = new List<int>();
            for (int i = 0; i < 6; i++)
            {
                int a = 0, b = i + 1, c = (i + 1) % 6 + 1;
                tris.Add(a); tris.Add(b); tris.Add(c);
                tris.Add(a); tris.Add(c); tris.Add(b);
            }
            var mesh = new Mesh { name = "FlatHex" };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static HexPos CubeRound(float x, float y, float z)
        {
            int rx = Mathf.RoundToInt(x);
            int ry = Mathf.RoundToInt(y);
            int rz = Mathf.RoundToInt(z);
            float dx = Mathf.Abs(rx - x), dy = Mathf.Abs(ry - y), dz = Mathf.Abs(rz - z);
            if (dx > dy && dx > dz) rx = -ry - rz;
            else if (dy > dz) ry = -rx - rz;
            else rz = -rx - ry;
            return new HexPos(rx, rz);
        }
    }
}
