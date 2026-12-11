using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
#if MWB_INPUTSYSTEM
using UnityEngine.InputSystem;
#endif

namespace MusicWithoutBorders
{
    /// <summary>
    /// Desktop play (XR Interaction Simulator running): an on-screen card listing the keys to move, look, grab,
    /// play and press panel buttons. F1 hides or shows it. With a real headset the foyer wall carries the Quest controls.
    /// </summary>
    public class ControlsHelp : MonoBehaviour
    {
        const string Text =
            "<b>CONTROLS</b>   <i>(F1 hides this)</i>\n" +
            "<b>Move</b>   W A S D     <b>Up / down</b>   Q / E\n" +
            "<b>Look around</b>   hold right mouse and move the mouse (or arrow keys)\n" +
            "<b>Aim</b>   the hand rays follow the mouse · Tab switches left / right / both hands\n" +
            "<b>Grab / let go</b>   G (grip) · let go of an exhibit and it returns to its place\n" +
            "<b>Learn about an exhibit</b>   look at it for two seconds: its info card opens\n" +
            "<b>Play a note / press a card button</b>   aim the ray and left-click, or T (trigger)\n" +
            "<b>Play by touch</b>   walk up and move a hand into the strings or drum head\n" +
            "<b>Stage</b>   carry a room's hero instrument to its glowing pad, or press \"Send to stage\" on its card\n" +
            "<b>Reset hands</b>   R";

        GameObject _card;
        float _nextLook;

        void Update()
        {
            if (!_card && Time.unscaledTime >= _nextLook)
            {
                _nextLook = Time.unscaledTime + 1f;
                if (FindFirstObjectByType<XRInteractionSimulator>()) Build();
            }
#if MWB_INPUTSYSTEM
            if (_card && Keyboard.current != null && Keyboard.current.f1Key.wasPressedThisFrame) _card.SetActive(!_card.activeSelf);
#endif
        }

        void Build()
        {
            _card = new GameObject("MWB_ControlsCard", typeof(RectTransform));
            _card.transform.SetParent(transform, false);
            var canvas = _card.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;
            var scaler = _card.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);

            var bg = new GameObject("Bg", typeof(RectTransform)).GetComponent<RectTransform>();
            bg.SetParent(_card.transform, false);
            bg.anchorMin = bg.anchorMax = bg.pivot = new Vector2(0, 0);
            bg.anchoredPosition = new Vector2(16, 16);
            bg.sizeDelta = new Vector2(760, 272);
            bg.gameObject.AddComponent<Image>().color = new Color(0.05f, 0.05f, 0.07f, 0.78f);

            var t = new GameObject("Text", typeof(RectTransform)).GetComponent<RectTransform>();
            t.SetParent(bg, false);
            t.anchorMin = Vector2.zero; t.anchorMax = Vector2.one;
            t.offsetMin = new Vector2(16, 10); t.offsetMax = new Vector2(-16, -10);
            var text = t.gameObject.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = 17;
            text.supportRichText = true;
            text.lineSpacing = 1.1f;
            text.color = Color.white;
            text.alignment = TextAnchor.UpperLeft;
            text.text = Text;
            text.raycastTarget = false;
        }
    }
}
