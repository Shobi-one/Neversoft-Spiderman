namespace Nightline.UI
{
    /// <summary>The rows of the Controls screen. Edit here when gameplay bindings change.</summary>
    static class ControlsList
    {
        public static readonly (string action, string keyboard, string gamepad)[] Rows =
        {
            ("Move",         "WASD",      "Left stick"),
            ("Look",         "Mouse",     "Right stick"),
            ("Jump",         "Space",     "South button"),
            ("Sprint",       "Shift",     "L3"),
            ("Tether swing", "Hold RMB",  "Hold RT"),
            ("Zip",          "Q",         "LB"),
            ("Punch",        "LMB",       "West button"),
            ("Tether shot",  "F",         "RB"),
            ("Interact",     "E",         "North button"),
        };
    }
}
