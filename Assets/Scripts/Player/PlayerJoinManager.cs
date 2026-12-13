using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;

/// <summary>
/// Put this on one object in the scene and assign the pre-placed players.
/// The first unassigned player is given to whichever device presses a button first.
/// A keyboard counts as one device, each gamepad as its own device.
/// </summary>
public class PlayerJoinManager : MonoBehaviour
{
    [Tooltip("Players in join order: the first device to press a button gets element 0, and so on.")]
    [SerializeField] private PlayerMovement[] players;

    [Tooltip("Logs every detected device and every join attempt to the Console. Handy for tracking down device problems.")]
    [SerializeField] private bool logJoinInfo = true;

    private IDisposable buttonListener;

    private void OnEnable()
    {
        buttonListener = InputSystem.onAnyButtonPress.Call(OnAnyButtonPress);
        InputSystem.onDeviceChange += OnDeviceChange;

        if (logJoinInfo)
        {
            Debug.Log($"[Join] Gamepads detected by Unity: {Gamepad.all.Count}");
            foreach (InputDevice device in InputSystem.devices)
                Debug.Log($"[Join] Device: {Describe(device)}");
        }
    }

    private void OnDisable()
    {
        buttonListener?.Dispose();
        InputSystem.onDeviceChange -= OnDeviceChange;
    }

    private void OnAnyButtonPress(InputControl control)
    {
        InputDevice device = control.device;

        // Only keyboards and gamepads can join (ignores mouse clicks etc.)
        if (!(device is Keyboard) && !(device is Gamepad))
        {
            Log($"Ignored a press on {Describe(device)}: only keyboards and gamepads can join.");
            return;
        }

        // This device already controls a player
        foreach (PlayerMovement player in players)
        {
            if (player.Device == device)
                return;
        }

        // Give it to the first free player
        foreach (PlayerMovement player in players)
        {
            if (!player.HasDevice)
            {
                player.AssignDevice(device);
                Log($"{player.name} joined with {Describe(device)}");
                return;
            }
        }

        Log($"Ignored a press on {Describe(device)}: every player already has a device.");
    }

    // Free the slot if a controller is unplugged, so it can rejoin by pressing a button
    private void OnDeviceChange(InputDevice device, InputDeviceChange change)
    {
        if (change != InputDeviceChange.Disconnected && change != InputDeviceChange.Removed)
            return;

        foreach (PlayerMovement player in players)
        {
            if (player.Device == device)
            {
                player.UnassignDevice();
                Log($"{player.name} lost {Describe(device)}");
            }
        }
    }

    private void Log(string message)
    {
        if (logJoinInfo)
            Debug.Log($"[Join] {message}");
    }

    private static string Describe(InputDevice device)
    {
        return $"{device.displayName} ({device.GetType().Name}, id {device.deviceId})";
    }
}
