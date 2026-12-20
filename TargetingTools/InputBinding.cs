using BepInEx.Configuration;
using Rewired;
using UnityEngine;

namespace TargetingTools;

/// <summary>
/// One bindable action: a keyboard key and/or a joystick button, each optional.
/// Joystick buttons are read through Rewired (the game's own input library), so every
/// button of a HOTAS is available, not just the first 20 that Unity's legacy input exposes.
/// </summary>
internal sealed class InputBinding
{
    private readonly string _label;
    private readonly ConfigEntry<KeyboardShortcut> _key;
    private readonly ConfigEntry<bool> _capture;
    private readonly ConfigEntry<string> _joystickName;
    private readonly ConfigEntry<int> _joystickButton;

    internal InputBinding(ConfigFile config, string section, string label, string what)
    {
        _label = label;

        // Order values make the Configuration Manager list them top to bottom in this order
        _key = config.Bind(section, "Key", new KeyboardShortcut(KeyCode.None),
            new ConfigDescription($"Keyboard key to {what}.", null,
                new ConfigurationManagerAttributes { Order = 4 }));

        _capture = config.Bind(section, "Bind Joystick Button", false,
            new ConfigDescription(
                $"Tick this, then press the joystick/HOTAS button you want to use to {what}. " +
                "It unticks itself once a button has been captured.", null,
                new ConfigurationManagerAttributes { Order = 3 }));

        _joystickName = config.Bind(section, "Joystick Name", "",
            new ConfigDescription(
                "Device the button is on (filled in by 'Bind Joystick Button'). Empty = any joystick.", null,
                new ConfigurationManagerAttributes { Order = 2 }));

        _joystickButton = config.Bind(section, "Joystick Button", -1,
            new ConfigDescription(
                "Button index on that device (filled in by 'Bind Joystick Button'). -1 = not bound.", null,
                new ConfigurationManagerAttributes { Order = 1 }));
    }

    /// <summary>Handles "press a button to bind". Returns true if a button was captured this frame.</summary>
    internal bool TickCapture()
    {
        if (!_capture.Value || !ReInput.isReady)
            return false;

        var joysticks = ReInput.controllers.Joysticks;
        for (int j = 0; j < joysticks.Count; j++)
        {
            Joystick joystick = joysticks[j];
            if (joystick == null || !joystick.GetAnyButtonDown())
                continue;

            for (int b = 0; b < joystick.buttonCount; b++)
            {
                if (!joystick.GetButtonDown(b))
                    continue;

                _joystickName.Value = Normalize(joystick.hardwareName ?? joystick.name);
                _joystickButton.Value = b;
                _capture.Value = false;

                Plugin.Notify($"{_label} bound to {_joystickName.Value} button {b + 1}");
                return true;
            }
        }

        return false;
    }

    internal bool IsHeld()
    {
        KeyCode key = _key.Value.MainKey;
        if (key != KeyCode.None && Input.GetKey(key))
            return true;

        Joystick joystick = FindJoystickWithButton(pressedThisFrame: false);
        return joystick != null;
    }

    private bool _wasHeld;
    private bool _fallbackLogged;

    /// <summary>
    /// True on the frame the binding goes from released to held. Must be called every frame.
    /// The edge is detected here rather than with Rewired's GetButtonDown, which is only
    /// valid inside the update loop Rewired itself runs in.
    /// </summary>
    internal bool WasPressed()
    {
        bool held = IsHeld();
        bool pressed = held && !_wasHeld;
        _wasHeld = held;
        return pressed;
    }

    /// <summary>One line describing the binding and whether its device is connected, for the log.</summary>
    internal string Describe()
    {
        string key = _key.Value.MainKey != KeyCode.None ? _key.Value.MainKey.ToString() : "none";
        int button = _joystickButton.Value;
        string joy = button < 0
            ? "none"
            : $"'{_joystickName.Value}' button {button + 1} ({(IsDeviceConnected() ? "connected" : "NOT connected")})";
        return $"{_label}: key {key}, joystick {joy}";
    }

    // Device names are compared trimmed and case-insensitively: the config file does not keep
    // leading or trailing spaces, and some devices report their name with padding.
    private static string Normalize(string name) => (name ?? "").Trim();

    private static bool NameMatches(Joystick joystick, string name)
    {
        name = Normalize(name);
        return name.Length == 0 ||
               string.Equals(Normalize(joystick.hardwareName), name, System.StringComparison.OrdinalIgnoreCase) ||
               string.Equals(Normalize(joystick.name), name, System.StringComparison.OrdinalIgnoreCase);
    }

    private bool IsDeviceConnected()
    {
        if (!ReInput.isReady)
            return false;

        string name = _joystickName.Value;
        var joysticks = ReInput.controllers.Joysticks;
        for (int j = 0; j < joysticks.Count; j++)
        {
            if (joysticks[j] != null && NameMatches(joysticks[j], name))
                return true;
        }

        return false;
    }

    private Joystick FindJoystickWithButton(bool pressedThisFrame)
    {
        int button = _joystickButton.Value;
        if (button < 0 || !ReInput.isReady)
            return null;

        string name = _joystickName.Value;

        if (!_fallbackLogged && ReInput.controllers.Joysticks.Count > 0 && !IsDeviceConnected())
        {
            _fallbackLogged = true;
            Plugin.LogWarning($"{_label}: joystick '{name}' is not connected, its button binding is inactive.");
        }

        var joysticks = ReInput.controllers.Joysticks;
        for (int j = 0; j < joysticks.Count; j++)
        {
            Joystick joystick = joysticks[j];
            if (joystick == null || button >= joystick.buttonCount)
                continue;

            if (!NameMatches(joystick, name))
                continue;

            if (pressedThisFrame ? joystick.GetButtonDown(button) : joystick.GetButton(button))
                return joystick;
        }

        return null;
    }
}

// Read by the BepInEx Configuration Manager through reflection (matched by class and field name).
// Harmless when the Configuration Manager is not installed.
#pragma warning disable CS0649
internal sealed class ConfigurationManagerAttributes
{
    public int? Order;
}
#pragma warning restore CS0649
