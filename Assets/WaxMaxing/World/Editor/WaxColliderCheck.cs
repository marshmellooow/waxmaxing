using System;
using UnityEditor;
using UnityEngine;
using WaxMaxing.World;

namespace WaxMaxing.Editor
{
    public static class WaxColliderCheck
    {
        // A private translated fixture keeps the casts clear of any open scene content.
        static readonly Vector3 FixtureOrigin = new Vector3(1024, 128, -1024);

        [MenuItem("WaxMaxing/Prüfen/Wachskollision")]
        public static void Run()
        {
            var root = new GameObject("WaxMaxing Collider-Test") { hideFlags = HideFlags.HideAndDontSave };
            root.transform.position = FixtureOrigin;
            try
            {
                var surface = root.AddComponent<WaxSurface>();
                var field = new WaxField(32, 8, 16, seed: 17);
                surface.Bind(field);
                float original = HeightAt(surface, 4.04f, 2.04f);
                float reference = HeightAt(surface, 2.35f, 2.04f);
                Require(Mathf.Abs(original) < .015f, "Ursprüngliche Wachshöhe");
                for(int layer = 0; layer < 2; layer++)
                for(int z = 5; z <= 10; z++)
                for(int x = 13; x <= 18; x++)
                {
                    var step = field.Cut((x + .5f) * WaxField.Cell, 1, (z + .5f) * WaxField.Cell,
                        0, -1, 0, 0, 255);
                    Require(step.MilliWu == 255, "Eindeutiger Abtrag je Rasterzelle");
                }
                Require(surface.PendingChunks >= 2, "Beide Seiten der Chunkgrenze werden aktualisiert");
                surface.Flush();
                Require(surface.PendingChunks == 0, "Abgearbeitete Kollisionsaufträge");
                float left = HeightAt(surface, 3.96f, 2.04f);
                float right = HeightAt(surface, 4.04f, 2.04f);
                Require(Mathf.Abs(left - original + .5f) < .02f && Mathf.Abs(left - right) < .01f,
                    "Verbundene Collider an der abgesenkten Naht");
                Require(Mathf.Abs(HeightAt(surface, 2.35f, 2.04f) - reference) < .01f,
                    "Unberührte Nachbarfläche");
                surface.Bind(WaxField.Restore(field.Capture()));
                Require(Mathf.Abs(HeightAt(surface, 4.04f, 2.04f) - right) < .01f,
                    "Identische Oberfläche nach spätem Beitritt");
                Debug.Log("WAX_COLLIDER_PASS | Chunknaht, 0,5-m-Einschnitt, tragende Nachbarfläche und geladener Stand.");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        static float HeightAt(WaxSurface surface, float x, float z)
        {
            var ray = new Ray(FixtureOrigin + new Vector3(x,1,z), Vector3.down);
            float height = float.NegativeInfinity;
            foreach(var collider in surface.GetComponentsInChildren<MeshCollider>())
            {
                Require(collider.sharedMesh != null
                    && collider.sharedMesh == collider.GetComponent<MeshFilter>().sharedMesh, "Render- und Kollisionsmesh");
                if(collider.Raycast(ray, out var hit, 3))
                    height = Mathf.Max(height, hit.point.y - FixtureOrigin.y);
            }
            Require(!float.IsNegativeInfinity(height), "Treffer auf fertig gebackenem MeshCollider");
            return height;
        }

        static void Require(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException("Wachskollision fehlgeschlagen: " + message);
        }
    }
}
