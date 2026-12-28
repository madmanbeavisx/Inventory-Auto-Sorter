using UnityEngine;
using UnityEngine.UI;

namespace InventoryAutoSorter.UI;

/// <summary>An invisible layer over the game's own UI, so that clicks in the filter builder do not reach the stash.</summary>
internal sealed class InputShield
{
    GameObject _layer;

    public void Show(bool on)
    {
        if (_layer == null)
        {
            if (!on) return;
            _layer = new GameObject("InventoryAutoSorter.Shield");
            Object.DontDestroyOnLoad(_layer);
            var canvas = _layer.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = short.MaxValue;
            _layer.AddComponent<GraphicRaycaster>();
            _layer.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.5f);
        }
        _layer.SetActive(on);
    }
}
