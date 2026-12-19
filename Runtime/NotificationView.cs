using System;
using System.Collections.Generic;
using Nox.UI.Declarative;

namespace Nox.Notifications.Runtime {
	internal static class NotificationView {
		public const float CARD_WIDTH = 340f;

		public static UiNode Build(INotification notification, NotificationDisplay display, bool showBar) {
			var parts = new List<UiNode>(2);

			var header = BuildHeader(notification);
			if (header != null)
				parts.Add(header);

			if (showBar)
				parts.Add(BuildProgress(display));

			return Ui.Column(
				Ui.Props(
					("width", "fill"),
					("height", "auto"),
					("padding", "14,10,14,10"),
					("gap", 6),
					("align", "top-left"),
					("src", "@drawable/panel"),
					("slice", true),
					("ppu", "@number/ppu-md"),
					("background", "@color/overlay"),
					("border", "@color/outline"),
					("hover", "@color/control-active"),
					("raycast", true),
					("onEnter", (Action)(() => display.SetHovered(true))),
					("onExit", (Action)(() => display.SetHovered(false)))
				),
				parts.ToArray()
			);
		}

		private static UiNode BuildHeader(INotification notification) {
			var title   = Escape(notification.Title);
			var message = Escape(notification.ContentText);

			if (string.IsNullOrEmpty(title) && string.IsNullOrEmpty(message))
				return null;

			var texts = new List<UiNode>(2);

			if (!string.IsNullOrEmpty(title))
				texts.Add(
					Ui.Text(
						title,
						Ui.Props(
							("width", "fill"),
							("size", 15),
							("bold", true),
							("color", "@color/text"),
							("lines", 1),
							("overflow", "ellipsis")
						)
					)
				);

			if (!string.IsNullOrEmpty(message))
				texts.Add(
					Ui.Text(
						message,
						Ui.Props(
							("width", "fill"),
							("size", 13),
							("color", "@color/text-muted"),
							("lines", 2),
							("overflow", "ellipsis")
						)
					)
				);

			return Ui.Column(
				Ui.Props(
					("width", "fill"),
					("height", "auto"),
					("gap", 2),
					("align", "top-left"),
					("raycast", false)
				),
				texts.ToArray()
			);
		}

		private static UiNode BuildProgress(NotificationDisplay display)
			=> Ui.Panel(
				Ui.Props(
					("width", "fill"),
					("height", 4),
					("background", "@color/control"),
					("raycast", false)
				),
				Ui.Image(
					(string)null,
					Ui.Props(
						("width", "fill"),
						("height", "fill"),
						("color", "@color/accent"),
						("raycast", false),
						("attach", display.FillHandler)
					)
				)
			);

		private static string Escape(string value)
			=> !string.IsNullOrEmpty(value) && value[0] == '@' && (value.Length < 2 || value[1] != '@')
				? "@" + value
				: value;
	}
}
