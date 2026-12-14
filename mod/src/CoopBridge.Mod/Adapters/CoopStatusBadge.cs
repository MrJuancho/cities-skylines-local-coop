using ColossalFramework.UI;
using CoopBridge.Core.Domain;
using UnityEngine;

namespace CoopBridge.Mod.Adapters
{
    public sealed class CoopStatusBadge
    {
        private const string PanelName = "CoopBridge_StatusBadgePanel";
        private const string LabelName = "CoopBridge_StatusBadgeLabel";

        private UIPanel _panel;
        private UILabel _label;

        public void Render(PlayerRole role, SessionConnectionState state, string detail)
        {
            string roleTag = role == PlayerRole.Host ? "P1 Host" : "P2 Client";
            string text = string.IsNullOrEmpty(detail)
                ? roleTag + " | " + state
                : roleTag + " | " + state + " — " + detail;

            EnsureCreated();
            if (_label != null)
            {
                _label.text = text;
            }

            UnityEngine.Debug.Log("[CoopBridge][Badge] " + text);
        }

        private void EnsureCreated()
        {
            if (_label != null)
            {
                return;
            }

            UIView view = UIView.GetAView();
            if (view == null)
            {
                return;
            }

            UIComponent existing = view.Find(PanelName);
            _panel = existing as UIPanel ?? view.AddUIComponent<UIPanel>();
            _panel.name = PanelName;
            _panel.size = new Vector2(360f, 28f);
            _panel.relativePosition = new Vector3(12f, 12f, 0f);
            _panel.isVisible = true;

            UIComponent existingLabel = _panel.Find(LabelName);
            _label = existingLabel as UILabel ?? _panel.AddUIComponent<UILabel>();
            _label.name = LabelName;
            _label.relativePosition = new Vector3(8f, 6f, 0f);
            _label.isVisible = true;
        }
    }
}
