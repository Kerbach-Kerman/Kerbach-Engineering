// Where the editor's part list ends, so that our windows open beside it instead of over it.
using KSP.UI;
using KSP.UI.Screens;
using UnityEngine;

namespace KerbachEngineering
{
    internal static class PartsList
    {
        const float Apart = 30;                             // past the list's scroll bar

        /// <summary>The first free place right of the list, level with the list's top, in units. False while there is no list.</summary>
        public static bool Edge(out Vector2 edge)
        {
            edge = Vector2.zero;
            RectTransform list = EditorPartList.Instance == null || EditorPartList.Instance.partListScrollRect == null ? null : EditorPartList.Instance.partListScrollRect.GetComponent<RectTransform>();
            if (list == null || UIMasterController.Instance == null) return false;
            var corners = new Vector3[4];
            list.GetWorldCorners(corners);
            Vector3 corner = RectTransformUtility.WorldToScreenPoint(UIMasterController.Instance.uiCamera, corners[2]);
            edge = new Vector2(corner.x / Scaled.Factor + Apart, Screen.height - corner.y / Scaled.Factor);
            return true;
        }

        /// <summary>For opening a window: moves it beside the list, unless the player has dragged it somewhere. put: where this method left it the last time.</summary>
        public static void Beside(int id, ref Rect window, ref Vector2 put)
        {
            Vector2 edge;
            if (put != Vector2.zero && (window.position - put).magnitude > 1 || !Edge(out edge)) return;
            // the list slides away in the editor's other screens, and on a narrow screen the whole window matters more than the list
            window.x = Mathf.Max(0, Mathf.Min(Mathf.Max(edge.x, 120), Screen.width - window.width * Resize.Of(id, window)));
            put = window.position;
        }
    }
}
