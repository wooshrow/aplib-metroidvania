using UnityEngine;

namespace Tests.AplibTests
{
    public class MetroidTestUtils
    {
        public static void DebugDraw2DSquare(Vector3 bottomLeft, float width, Color color, float duration = 0f)
        {
            Vector3 topLeft     = bottomLeft + new Vector3(0f, width, 0);
            Vector3 topRight    = bottomLeft + new Vector3(width, width, 0);
            Vector3 bottomRight = bottomLeft + new Vector3(width, 0f, 0);
            Debug.DrawLine(bottomLeft, topLeft, color, duration);
            Debug.DrawLine(topLeft, topRight, color, duration);
            Debug.DrawLine(topRight, bottomRight, color, duration);
            Debug.DrawLine(bottomRight, bottomLeft, color, duration);
        }
    }
}