using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;


public class PlayerJoinManager : MonoBehaviour
{
    [Tooltip("Players in join order: the first device to press a button gets element 0, and so on.")]
    [SerializeField] private PlayerMovement[] players;

    private IDisposable buttonListener;

    private void OnEnable()
    {
        buttonListener = InputSystem.onAnyButtonPress.Call(OnAnyButtonPress);
        InputSystem.onDeviceChange += OnDeviceChange;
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
            return;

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
                Debug.Log($"{player.name} joined with {device.displayName}");
                return;
            }
        }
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
                Debug.Log($"{player.name} lost {device.displayName}");
            }
        }
    }

}
