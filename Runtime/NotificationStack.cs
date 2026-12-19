using System.Collections.Generic;
using Nox.CCK.UI;
using Nox.CCK.Utils;
using UnityEngine;
using Logger = Nox.CCK.Utils.Logger;

namespace Nox.Notifications.Runtime {
	public class NotificationStack : MonoBehaviour {
		[Header("Stacking")]
		[SerializeField]
		[Tooltip("Z offset between stacked notifications (depth).")]
		private float m_ZOffset = 0.10f;

		[SerializeField]
		[Tooltip("Y offset between stacked notifications.")]
		private float m_YOffset = 0.10f;

		[SerializeField]
		[Tooltip("Maximum number of visible notifications.")]
		private int m_MaxVisible = 5;

		[SerializeField]
		[Tooltip("Scale reduction per position in the stack (0 = no scaling).")]
		[Range(0f, 0.2f)]
		private float m_ScaleStep = 0.05f;

		private readonly List<NotificationDisplay> _active = new();

		public void Initialize() {
			Logger.Log("NotificationStack.Awake: subscribing to events.", tag: "Notifications");
			EnsureScrollFix();
			Main.Instance.OnNotificationPosted.AddListener(OnNotificationPosted);
			Main.Instance.OnNotificationCancelled.AddListener(OnNotificationCancelled);
		}

		private void OnDestroy() {
			Main.Instance.OnNotificationPosted.RemoveListener(OnNotificationPosted);
			Main.Instance.OnNotificationCancelled.RemoveListener(OnNotificationCancelled);
		}

		private void LateUpdate() {
			if (_active.Count > 0)
				ApplyStacking();
		}

		private void EnsureScrollFix() {
			var canvas = GetComponentInParent<Canvas>();
			if (canvas)
				canvas.gameObject.GetOrAddComponent<ScrollWheelFix>();
		}

		private void OnNotificationPosted(INotification notification) {
			for (var i = 0; i < _active.Count; i++) {
				var existing = _active[i];
				if (!existing || existing.NotificationId != notification.Id)
					continue;

				existing.Bind(notification);
				ApplyStacking();
				return;
			}

			var display = CreateDisplay(notification);
			_active.Insert(0, display);
			Trim();
			ApplyStacking();
		}

		private void OnNotificationCancelled(int id) {
			for (var i = 0; i < _active.Count; i++) {
				if (!_active[i] || _active[i].NotificationId != id)
					continue;

				var display = _active[i];
				_active.RemoveAt(i);

				if (display)
					display.gameObject.Destroy();

				break;
			}

			ApplyStacking();
		}

		private NotificationDisplay CreateDisplay(INotification notification) {
			var item = new GameObject("[Notification]", typeof(RectTransform));
			var rect = (RectTransform)item.transform;
			rect.SetParent(transform, false);
			rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
			rect.pivot = new Vector2(0.5f, 0f);
			rect.localRotation = Quaternion.identity;
			rect.localScale = Vector3.one;
			rect.sizeDelta = new Vector2(NotificationView.CARD_WIDTH, 0f);

			var display = item.GetOrAddComponent<NotificationDisplay>();
			display.Bind(notification);
			return display;
		}

		private void Trim() {
			while (_active.Count > m_MaxVisible) {
				var index = _active.Count - 1;
				var oldest = _active[index];
				_active.RemoveAt(index);

				if (!oldest)
					continue;

				if (oldest.NotificationId > 0 && Main.Instance != null && Main.Instance.IsPosted(oldest.NotificationId))
					Main.Instance.Cancel(oldest.NotificationId);

				if (oldest)
					oldest.gameObject.Destroy();
			}
		}

		private void ApplyStacking() {
			_active.RemoveAll(display => !display);

			var spacing = Mathf.Abs(m_YOffset);
			var y = 0f;

			for (var i = 0; i < _active.Count; i++) {
				var display = _active[i];
				if (!display)
					continue;

				var scale = Mathf.Max(0.5f, 1f - i * m_ScaleStep);
				var rect = display.transform as RectTransform;

				if (rect) {
					rect.localScale = Vector3.one * scale;
					rect.localPosition = new Vector3(0f, y, -i * m_ZOffset);
				}

				y += display.Height * scale + spacing;
			}
		}
	}
}