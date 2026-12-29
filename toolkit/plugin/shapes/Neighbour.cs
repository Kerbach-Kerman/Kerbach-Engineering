// Reads the skin of the part next to this one. Used by the fitted cowls, the procedural fuselage and the designed engines, so it is compiled into two plugins.
using System.Collections.Generic;
using UnityEngine;

namespace KerbachEngineering
{
    static class Neighbour
    {
        /// <summary>The faces of all meshes a part shows, three corners each, moved by a matrix from world space.</summary>
        public static List<Vector3> Triangles(Part from, Part other, Matrix4x4 fromWorld)
        {
            var triangles = new List<Vector3>();
            foreach (MeshFilter filter in other.GetComponentsInChildren<MeshFilter>(false))
            {
                Mesh mesh = filter.sharedMesh;
                Renderer renderer = filter.GetComponent<Renderer>();
                if (mesh == null || !mesh.isReadable || renderer == null || !renderer.enabled) continue;
                if (filter.GetComponentInParent<Part>() != other) continue;                 // a part attached to it in turn
                Matrix4x4 m = fromWorld * filter.transform.localToWorldMatrix;
                Vector3[] vertices = mesh.vertices;
                foreach (int index in mesh.triangles) triangles.Add(m.MultiplyPoint3x4(vertices[index]));
            }
            return triangles;
        }
    }
}
