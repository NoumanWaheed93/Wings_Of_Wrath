using AircraftController;
using UnityEngine;
using UnityEngine.UI;

namespace Game
{
    /// <summary>
    /// Shows the player pilot's stamina as a bar, and darkens the screen as they grey out and black out.
    /// The bar fills by stretching <see cref="fill"/>'s right anchor, so it needs no sprite.
    /// </summary>
    public class PilotStaminaView : MonoBehaviour
    {
        [SerializeField, Tooltip("Stretched from the left of its parent by the share of stamina left.")]
        private RectTransform fill;
        [SerializeField, Tooltip("Optional. Tinted from low to full colour.")]
        private Graphic fillGraphic;
        [SerializeField]
        private Color fullColor = new Color(0.3f, 0.9f, 0.4f);
        [SerializeField]
        private Color lowColor = new Color(0.95f, 0.25f, 0.2f);
        [SerializeField, Tooltip("Optional. A full-screen black graphic, faded in as the pilot greys out.")]
        private Graphic blackoutOverlay;

        private PilotStamina pilot;
        public PilotStamina Pilot { get => pilot; set => pilot = value; }

        private void Update()
        {
            if (pilot == null)
            {
                return;
            }

            float fraction = pilot.StaminaFraction;
            fill.anchorMin = new Vector2(0f, fill.anchorMin.y);
            fill.anchorMax = new Vector2(fraction, fill.anchorMax.y);

            if (fillGraphic != null)
            {
                fillGraphic.color = Color.Lerp(lowColor, fullColor, fraction);
            }

            if (blackoutOverlay != null)
            {
                Color color = blackoutOverlay.color;
                color.a = pilot.VisionDimming;
                blackoutOverlay.color = color;
            }
        }
    }
}
