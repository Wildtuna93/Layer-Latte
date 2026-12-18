using UnityEngine;

namespace LayerLatte
{
    public class SlotMarker : MonoBehaviour
    {
        public int number = 1;
        public bool guest;

        void OnDrawGizmos()
        {
            float scale = transform.lossyScale.x;
            if (scale < 0.0001f) scale = 1f;
            Vector3 center = transform.position;
            Gizmos.color = guest ? new Color(0.88f, 0.44f, 0.16f, 0.95f) : new Color(0.25f, 0.48f, 0.78f, 0.95f);
            Gizmos.DrawWireSphere(center, 34f * scale);
            Gizmos.DrawSphere(center, 7f * scale);
            DrawDigit(center + Vector3.up * 48f * scale, number, 18f * scale);
        }

        static void DrawDigit(Vector3 origin, int value, float size)
        {
            int[,] bits =
            {
                { 1, 1, 1, 1, 1, 1, 0 },
                { 0, 1, 1, 0, 0, 0, 0 },
                { 1, 1, 0, 1, 1, 0, 1 },
                { 1, 1, 1, 1, 0, 0, 1 },
                { 0, 1, 1, 0, 0, 1, 1 },
                { 1, 0, 1, 1, 0, 1, 1 },
                { 1, 0, 1, 1, 1, 1, 1 },
                { 1, 1, 1, 0, 0, 0, 0 },
                { 1, 1, 1, 1, 1, 1, 1 }
            };
            int digit = Mathf.Clamp(value, 0, 8);
            Vector3[] points =
            {
                origin + new Vector3(-size, size, 0f),
                origin + new Vector3(size, size, 0f),
                origin + new Vector3(size, 0f, 0f),
                origin + new Vector3(size, -size, 0f),
                origin + new Vector3(-size, -size, 0f),
                origin + new Vector3(-size, 0f, 0f),
                origin + new Vector3(-size, size, 0f)
            };
            int[,] edges =
            {
                { 0, 1 }, { 1, 2 }, { 2, 3 }, { 3, 4 }, { 4, 5 }, { 5, 0 }, { 5, 2 }
            };
            var previous = Gizmos.color;
            Gizmos.color = Color.white;
            for (int i = 0; i < 7; i++)
            {
                if (bits[digit, i] == 0) continue;
                Gizmos.DrawLine(points[edges[i, 0]], points[edges[i, 1]]);
            }
            Gizmos.color = previous;
        }
    }
}
