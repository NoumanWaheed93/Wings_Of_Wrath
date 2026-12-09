using UnityEngine;

namespace Common
{
    public class PositionIndicator : MonoBehaviour
    {
        [SerializeField]
        private Transform target;

        public Transform Target { get => target; set => target = value; }

        private Camera cam;

        private void Awake()
        {
            cam = Camera.main;
        }

        private void Update()
        {
            transform.position = GetIndicatorPosition();
        }

        /// <summary>
        /// The target's screen position, or the point on the screen edge in the target's direction when it is off-screen.
        /// The indicator is kept fully on screen.
        /// </summary>
        private Vector2 GetIndicatorPosition()
        {
            Vector3 screenPoint = cam.WorldToScreenPoint(target.position);
            Vector2 screenCenter = new Vector2(Screen.width, Screen.height) * 0.5f;
            Vector2 extents = screenCenter - GetHalfSizeOnScreen();

            Vector2 offset = (Vector2)screenPoint - screenCenter;
            bool isBehindCamera = screenPoint.z < 0;
            if (isBehindCamera)
            {
                // A point behind the camera projects mirrored through the screen center.
                offset = -offset;
            }

            bool isOnScreen = !isBehindCamera && Mathf.Abs(offset.x) <= extents.x && Mathf.Abs(offset.y) <= extents.y;
            if (isOnScreen)
            {
                return screenPoint;
            }

            if (offset.sqrMagnitude < 0.0001f)
            {
                offset = Vector2.down;
            }

            // Scale the direction so it ends on the edge of the screen.
            float scaleX = offset.x != 0 ? extents.x / Mathf.Abs(offset.x) : float.MaxValue;
            float scaleY = offset.y != 0 ? extents.y / Mathf.Abs(offset.y) : float.MaxValue;
            return screenCenter + offset * Mathf.Min(scaleX, scaleY);
        }

        private Vector2 GetHalfSizeOnScreen()
        {
            if (transform is RectTransform rectTransform)
            {
                return Vector2.Scale(rectTransform.rect.size, rectTransform.lossyScale) * 0.5f;
            }

            return Vector2.zero;
        }
    }
}
