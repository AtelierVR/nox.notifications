using System;
using Nox.CCK.Utils;
using Nox.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Nox.Notifications.Runtime {
	public sealed class NotificationDisplay : MonoBehaviour, IPointerClickHandler {
		private const float DEFAULT_DURATION = 5f;

		private static Sprite _whiteSprite;

		private IUiView _view;
		private IUiAPI _ui;
		private RectTransform _rect;
		private INotification _notification;
		private Image _fill;
		private string _contentKey;
		private float _duration;
		private float _elapsed;
		private float _phase;
		private float _ratio = -1f;
		private float _height;
		private bool _indeterminate;
		private bool _hovered;

		public int NotificationId { get; private set; }

		public float Height
			=> _height;

		public Action<Image> FillHandler { get; private set; }

		private static Sprite WhiteSprite {
			get {
				if (_whiteSprite == null) {
					var texture = Texture2D.whiteTexture;
					_whiteSprite = Sprite.Create(
						texture,
						new Rect(0f, 0f, texture.width, texture.height),
						new Vector2(0.5f, 0.5f),
						100f
					);
					_whiteSprite.name = "[notification-fill]";
				}

				return _whiteSprite;
			}
		}

		private void Awake() {
			_rect       = (RectTransform)transform;
			FillHandler = ApplyFill;
		}

		private void OnDestroy() {
			if (_view == null)
				return;

			_view.Unmount();
			_view = null;
		}

		public void Bind(INotification notification) {
			if (notification == null)
				return;

			_notification  = notification;
			NotificationId = notification.Id;
			ReadTiming(notification);

			if (_view == null) {
				_ui   = Main.CoreAPI?.ModAPI?.GetMod("ui")?.GetInstance<IUiAPI>();
				_view = _ui?.MakeView(_rect, true);
				if (_view == null)
					return;

				ConfigureContent(_view.Content);
			}

			var key = (notification.Title ?? string.Empty) + "\u0001" + (notification.ContentText ?? string.Empty) + "\u0001" + ShowBar;
			if (_contentKey == key)
				return;

			_contentKey = key;
			_view.Render(NotificationView.Build(notification, this, ShowBar));
		}

		public void SetHovered(bool hovered)
			=> _hovered = hovered;

		public void OnPointerClick(PointerEventData eventData) {
			if (eventData.button != PointerEventData.InputButton.Left)
				return;

			Activate();
		}

		private void Activate() {
			var notification = _notification;
			if (notification == null)
				return;

			var actions = notification.Actions;
			if (actions != null && actions.Length > 0 && !string.IsNullOrEmpty(actions[0].ActionId)) {
				Main.Instance?.InvokeAction(NotificationId, actions[0].ActionId);
				return;
			}

			NavigateDefault(notification);

			if (notification.AutoCancel)
				Main.Instance?.Cancel(NotificationId);
		}

		private void NavigateDefault(INotification notification) {
			if (notification.Category != NotificationCategory.FriendRequest || string.IsNullOrEmpty(notification.SenderId))
				return;

			_ui?.NavigateActive("users", ("identifier", notification.SenderId));
		}

		private void ReadTiming(INotification notification) {
			_duration      = notification.IsOngoing ? 0f : DEFAULT_DURATION;
			_indeterminate = false;
			_ratio         = -1f;

			if (notification is not INotificationCompat compat)
				return;

			if (compat.TimeoutAfter.HasValue)
				_duration = (float)compat.TimeoutAfter.Value.TotalSeconds;

			_indeterminate = compat.ProgressIndeterminate;

			if (compat.ProgressMax > 0)
				_ratio = Mathf.Clamp01((float)compat.Progress / compat.ProgressMax);

			if (!compat.TimeoutAfter.HasValue && (_indeterminate || _ratio >= 0f))
				_duration = 0f;
		}

		private bool ShowBar
			=> _duration > 0f || _ratio >= 0f || _indeterminate;

		private static void ConfigureContent(RectTransform content) {
			if (!content)
				return;

			var group = content.GetOrAddComponent<VerticalLayoutGroup>();
			group.childAlignment         = TextAnchor.MiddleCenter;
			group.childControlWidth      = true;
			group.childControlHeight     = true;
			group.childForceExpandWidth  = true;
			group.childForceExpandHeight = false;
			group.childScaleWidth        = false;
			group.childScaleHeight       = false;
			group.spacing                = 0f;

			var fitter = content.GetOrAddComponent<ContentSizeFitter>();
			fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
			fitter.verticalFit   = ContentSizeFitter.FitMode.PreferredSize;
		}

		private void ApplyFill(Image image) {
			_fill = image;
			if (!_fill)
				return;

			EnsureFill();
			_fill.fillAmount = CurrentFill(0f);
			_fill.enabled    = false;
		}

		private void EnsureFill() {
			if (_fill.sprite == null)
				_fill.sprite = WhiteSprite;

			if (_fill.type == Image.Type.Filled)
				return;

			_fill.type       = Image.Type.Filled;
			_fill.fillMethod = Image.FillMethod.Horizontal;
			_fill.fillOrigin = (int)Image.OriginHorizontal.Left;
		}

		private float CurrentFill(float delta) {
			if (_indeterminate) {
				_phase += delta * 1.1f;
				return Mathf.Lerp(0.15f, 1f, Mathf.PingPong(_phase, 1f));
			}

			if (_ratio >= 0f)
				return _ratio;

			if (_duration > 0f)
				return Mathf.Clamp01(1f - _elapsed / _duration);

			return 0f;
		}

		private void Update() {
			if (_view == null)
				return;

			var delta = Time.unscaledDeltaTime;

			if (_duration > 0f && !_hovered)
				_elapsed += delta;

			TrackHeight();

			if (_fill) {
				EnsureFill();
				_fill.fillAmount = CurrentFill(delta);
				_fill.enabled    = true;
			}

			if (_duration > 0f && !_hovered && _elapsed >= _duration)
				Expire();
		}

		private void TrackHeight() {
			var content = _view.Content;
			if (!content)
				return;

			var height = content.rect.height;
			if (Mathf.Abs(_height - height) <= 0.5f)
				return;

			_height = height;
			_rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
		}

		private void Expire() {
			if (NotificationId > 0)
				Main.Instance?.Cancel(NotificationId);
			else
				gameObject.Destroy();
		}
	}
}
