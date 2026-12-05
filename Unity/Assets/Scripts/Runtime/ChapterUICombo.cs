using UnityEngine;
using UnityEngine.UI;

namespace Seven
{
    /// <summary>
    /// QF55 (36): the combo counter in a boss fight - "5 HITS" just above her own bar (bottom left), white on the soft dark panel
    /// (ChapterUI's readable-text style), a small pop on each new hit; it shows from the second hit and goes once the combo lapses.
    /// Strictly monochrome.
    /// </summary>
    public partial class ChapterUI
    {
        RectTransform _comboRoot; Text _comboText; Image _comboPanel; int _comboShown; float _comboPopT = -9f;

        /// <summary>The current combo (0 or 1 = hidden).</summary>
        public void ComboCount(int hits)
        {
            if (hits < 2 && _comboRoot == null) return;
            if (_comboRoot == null)
            {
                BuildBars();
                var root = _herRoot.parent;
                var g = new GameObject("ComboCounter", typeof(RectTransform)); g.transform.SetParent(root, false); _comboRoot = (RectTransform)g.transform;
                _comboRoot.anchorMin = _comboRoot.anchorMax = _comboRoot.pivot = new Vector2(0f, 0f);
                _comboRoot.anchoredPosition = new Vector2(24f, 84f); _comboRoot.sizeDelta = new Vector2(160f, 40f);
                _comboPanel = Panel(_comboRoot, new Vector2(0f, 0f), new Vector2(-10f, -6f), new Vector2(150f, 50f), 0.45f);
                _comboText = MakeText(_comboRoot, "", 26, TextAnchor.MiddleLeft, new Vector2(4f, 0f), new Vector2(160f, 40f)); _comboText.fontStyle = FontStyle.Bold;
                var rt = (RectTransform)_comboText.transform; rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 0.5f); rt.anchoredPosition = new Vector2(4f, 0f);   // QF55: centred in its panel (it sat 20 px above it)
            }
            bool on = hits >= 2;
            if (_comboRoot.gameObject.activeSelf != on) _comboRoot.gameObject.SetActive(on);
            if (!on) { _comboShown = 0; return; }
            if (hits != _comboShown) { _comboShown = hits; _comboText.text = hits + " HITS"; _comboPopT = Time.unscaledTime; }
            float k = Mathf.Clamp01((Time.unscaledTime - _comboPopT) / 0.16f);
            _comboRoot.localScale = Vector3.one * (1f + 0.18f * (1f - k) * (1f - k));
            ((RectTransform)_comboPanel.transform).sizeDelta = new Vector2(Mathf.Max(120f, _comboText.preferredWidth + 28f), 50f);
        }
    }
}
