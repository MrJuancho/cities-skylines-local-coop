using ColossalFramework.UI;
using CoopBridge.Core.Domain;
using CoopBridge.Core.Services;
using UnityEngine;

namespace CoopBridge.Mod.Adapters
{
    public sealed class MainMenuJoinButton
    {
        private const string ButtonName = "CoopBridge_JoinLocalCoopButton";
        private const string NoticeName = "CoopBridge_JoinLocalCoopNotice";

        private UIButton _button;
        private UILabel _noticeLabel;

        public void AttachIfClient(CoopSessionCoordinator coordinator)
        {
            if (coordinator == null
                || coordinator.ActiveManifest == null
                || coordinator.ActiveManifest.Player.Role != PlayerRole.Client)
            {
                return;
            }

            UIView view = UIView.GetAView();
            if (view == null)
            {
                return;
            }

            UIComponent hostContainer = view.Find("MainMenu") ?? view;
            if (hostContainer.Find(ButtonName) != null)
            {
                return;
            }

            _button = hostContainer.AddUIComponent<UIButton>();
            _button.name = ButtonName;
            _button.text = "Join Local Co-Op";
            _button.size = new Vector2(220f, 36f);
            _button.relativePosition = new Vector3(20f, 20f, 0f);
            _button.isVisible = true;

            _noticeLabel = hostContainer.AddUIComponent<UILabel>();
            _noticeLabel.name = NoticeName;
            _noticeLabel.text = string.Empty;
            _noticeLabel.relativePosition = new Vector3(20f, 62f, 0f);
            _noticeLabel.isVisible = false;

            _button.eventClick += (component, eventParam) =>
            {
                BridgeActionResult result = coordinator.RequestJoin();
                if (!result.Success)
                {
                    _noticeLabel.text = result.Message;
                    _noticeLabel.isVisible = true;
                }
                else
                {
                    _noticeLabel.isVisible = false;
                }
            };
        }
    }
}
