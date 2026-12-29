using System.Collections.Generic;
using Lucid.Art;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR;
using InputDevice = UnityEngine.XR.InputDevice;
using CommonUsages = UnityEngine.XR.CommonUsages;

namespace Gallery
{
    /// Whoever is visiting: a head, two hands and what they are asking for. With a headset on it follows the headset and
    /// its controllers; without one it is a mouse and a keyboard. The rest of the gallery does not know which.
    public sealed class Person
    {
        const float Eyes = 1.65f, Look = 0.08f, Turn = 30f;

        public readonly Transform Rig, Head;
        readonly Transform[] hands = new Transform[2];
        readonly Vector3[] was = new Vector3[2];
        readonly List<InputDevice> eyes = new List<InputDevice>();
        float up, looked;
        bool trigger, button, turned, locked;

        /// A headset is on. Then nothing is drawn on the screen's glass, and cards stand in the place.
        public bool Worn { get; private set; }
        /// At a desk: the mouse is ours, from the first click until it is let go.
        public bool Held { get; private set; }
        public bool Select { get; private set; }
        public bool Back { get; private set; }
        public Vector2 Walk { get; private set; }
        /// Where the right hand points from, and along what.
        public Vector3 From { get; private set; }
        public Vector3 Along { get; private set; }
        public bool Pointing { get; private set; }
        /// At a desk: Q is down, which stands for a squeeze of the left hand.
        public bool Asks { get; private set; }
        /// Where the right hand is.
        public Vector3 HandAt => hands[1].position;

        public Person()
        {
            Rig = new GameObject("Rig").transform;
            Head = new GameObject("Head") { tag = "MainCamera" }.transform;
            Head.SetParent(Rig, false);
            Head.localPosition = Vector3.up * Eyes;
            for (var i = 0; i < 2; i++)
            {
                hands[i] = new GameObject(i == 0 ? "Left hand" : "Right hand").transform;
                hands[i].SetParent(Rig, false);
            }
            Along = Vector3.forward;
        }

        public void Read()
        {
            if (!Worn && XRSettings.isDeviceActive) PutOn();
            if (Worn) Wearing();
            else Desk();
        }

        public void LetGo()
        {
            Held = locked = false;
            Cursor.lockState = CursorLockMode.None;
        }

        void PutOn()
        {
            Worn = true;
            LetGo();
            var all = new List<XRInputSubsystem>();
            SubsystemManager.GetSubsystems(all);
            foreach (var s in all) s.TrySetTrackingOriginMode(TrackingOriginModeFlags.Floor);
            Follow(Head, "<XRHMD>/centerEyePosition", "<XRHMD>/centerEyeRotation");
            Follow(hands[0], "<XRController>{LeftHand}/devicePosition", "<XRController>{LeftHand}/deviceRotation");
            Follow(hands[1], "<XRController>{RightHand}/devicePosition", "<XRController>{RightHand}/deviceRotation");
        }

        /// Added only when there is something to follow: with no headset this would hold the head on the floor.
        static void Follow(Transform what, string position, string rotation)
        {
            var d = what.gameObject.AddComponent<TrackedPoseDriver>();
            d.positionInput = new InputActionProperty(new InputAction(what.name + " position", binding: position, expectedControlType: "Vector3"));
            d.rotationInput = new InputActionProperty(new InputAction(what.name + " rotation", binding: rotation, expectedControlType: "Quaternion"));
        }

        static InputDevice Device(int which) => InputDevices.GetDeviceAtXRNode(which == 0 ? XRNode.LeftHand : XRNode.RightHand);

        void Wearing()
        {
            var right = Device(1);
            var down = right.isValid && right.TryGetFeatureValue(CommonUsages.triggerButton, out var t) && t;
            var second = right.isValid && right.TryGetFeatureValue(CommonUsages.secondaryButton, out var b) && b;
            Select = down && !trigger;
            Back = second && !button;
            trigger = down;
            button = second;
            Walk = Stick(0);
            Pointing = right.isValid;
            From = hands[1].position;
            Along = hands[1].forward;

            // A turn all at once: a smooth one is what makes people ill. The stick must come back before it turns again.
            var side = Stick(1).x;
            if (Mathf.Abs(side) < 0.4f) turned = false;
            else if (!turned && Mathf.Abs(side) > 0.7f)
            {
                turned = true;
                Rig.RotateAround(Head.position, Vector3.up, Mathf.Sign(side) * Turn);
            }
        }

        static Vector2 Stick(int which)
        {
            var device = Device(which);
            return device.isValid && device.TryGetFeatureValue(CommonUsages.primary2DAxis, out var stick) ? stick : Vector2.zero;
        }

        void Desk()
        {
            Select = Back = false;
            Walk = Vector2.zero;
            var mouse = Mouse.current;
            var keys = Keyboard.current;
            // Taken away by the system, as when another window comes forward.
            var now = Cursor.lockState == CursorLockMode.Locked;
            if (locked && !now) Held = false;
            locked = now;
            if (mouse != null)
            {
                // The first click only takes the mouse.
                if (mouse.leftButton.wasPressedThisFrame)
                {
                    if (Held) Select = true;
                    else
                    {
                        Held = true;
                        Cursor.lockState = CursorLockMode.Locked;
                    }
                }
                if (Held)
                {
                    var by = mouse.delta.ReadValue() * Look;
                    up = Mathf.Clamp(up - by.y, -85f, 85f);
                    Rig.Rotate(0f, by.x, 0f, Space.World);
                }
            }
            Head.localRotation = Quaternion.Euler(up, 0f, 0f);
            if (keys != null)
            {
                float Key(UnityEngine.InputSystem.Controls.KeyControl a, UnityEngine.InputSystem.Controls.KeyControl b) => a.isPressed || b.isPressed ? 1f : 0f;
                Walk = new Vector2(Key(keys.dKey, keys.rightArrowKey) - Key(keys.aKey, keys.leftArrowKey),
                    Key(keys.wKey, keys.upArrowKey) - Key(keys.sKey, keys.downArrowKey));
                Back = keys.escapeKey.wasPressedThisFrame;
                Asks = keys.qKey.isPressed;
            }
            Pointing = true;
            From = Head.position;
            Along = Head.forward;
            // One hand, on the right: E holds it out, and the right button closes it.
            var reach = keys != null && keys.eKey.isPressed;
            var hand = hands[1];
            hand.localPosition = Head.localPosition + Head.localRotation * new Vector3(0.12f, -0.18f, reach ? 0.72f : 0.42f);
            hand.localRotation = Head.localRotation;
        }

        ArtHand Hand(int which, float deltaTime)
        {
            var at = hands[which];
            var hand = new ArtHand { position = at.position, rotation = at.rotation };
            if (Worn)
            {
                var device = Device(which);
                hand.tracked = device.isValid;
                if (!hand.tracked) return new ArtHand { rotation = Quaternion.identity };
                if (device.TryGetFeatureValue(CommonUsages.deviceVelocity, out var speed)) hand.velocity = Rig.TransformDirection(speed);
                if (device.TryGetFeatureValue(CommonUsages.grip, out var grip)) hand.grip = grip;
                return hand;
            }
            var closed = which == 1 && Mouse.current != null && Mouse.current.rightButton.isPressed;
            hand.tracked = which == 1 && (closed || Keyboard.current != null && Keyboard.current.eKey.isPressed);
            hand.grip = closed ? 1f : 0f;
            if (deltaTime > 0f) hand.velocity = Vector3.ClampMagnitude((at.position - was[which]) / deltaTime, 8f);
            was[which] = at.position;
            return hand;
        }

        /// Where the eyes rest, when the headset says. Asked for again every two seconds, since a headset may start to tell
        /// after the app has started.
        bool Gaze(out Vector3 from, out Vector3 along)
        {
            from = along = default;
            if (!Worn) return false;
            if (eyes.Count == 0 && Time.unscaledTime - looked > 2f)
            {
                looked = Time.unscaledTime;
                InputDevices.GetDevicesWithCharacteristics(InputDeviceCharacteristics.EyeTracking, eyes);
            }
            foreach (var device in eyes)
            {
                if (!device.isValid || !device.TryGetFeatureValue(CommonUsages.isTracked, out var tracked) || !tracked) continue;
                if (!device.TryGetFeatureValue(CommonUsages.devicePosition, out var at) || !device.TryGetFeatureValue(CommonUsages.deviceRotation, out var turn)) continue;
                from = Rig.TransformPoint(at);
                along = Rig.TransformDirection(turn * Vector3.forward);
                return true;
            }
            if (eyes.Count > 0 && !eyes[0].isValid) eyes.Clear();
            return false;
        }

        public void Feel(int which, float strong, float seconds)
        {
            var device = Device(which);
            if (device.isValid) device.SendHapticImpulse(0u, Mathf.Clamp01(strong), seconds);
        }

        /// What a painted place asks for each frame, but for sound and for moving the person, which are the gallery's.
        public ArtContext Now()
        {
            var ctx = new ArtContext
            {
                rig = Rig, head = Head, deltaTime = Time.deltaTime, walk = Walk,
                pointing = Pointing, pointerOrigin = From, pointerDirection = Along, select = Select,
                left = Hand(0, Time.deltaTime), right = Hand(1, Time.deltaTime),
                feel = Feel,
            };
            ctx.gazing = Gaze(out ctx.gazeOrigin, out ctx.gazeDirection);
            return ctx;
        }
    }
}
