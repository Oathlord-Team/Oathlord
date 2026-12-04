// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Client.Graphics;
using Robust.Client.UserInterface.Controls;

namespace Content.Oathlord.Client.UserInterface.Controls;

/// <summary>
/// A panel container that has StyleBoxFlat override with colors, to remove boilerplate.
/// </summary>
public sealed class ColorRect : PanelContainer
{
    /// <summary>
    /// The flat style that is used on the panel container.
    /// </summary>
    private StyleBoxFlat _style = new();

    /// <summary>
    /// The color of the border
    /// </summary>
    public Color BorderColor
    {
        get => _style.BorderColor;
        set => _style.BorderColor = value;
    }

    /// <summary>
    /// The color of the background
    /// </summary>
    public Color BackgroundColor
    {
        get => _style.BackgroundColor;
        set => _style.BackgroundColor = value;
    }

    /// <summary>
    /// The thickness of the border
    /// </summary>
    public Thickness BorderThickness
    {
        get => _style.BorderThickness;
        set => _style.BorderThickness = value;
    }

    public ColorRect()
    {
        PanelOverride = _style;
    }
}
