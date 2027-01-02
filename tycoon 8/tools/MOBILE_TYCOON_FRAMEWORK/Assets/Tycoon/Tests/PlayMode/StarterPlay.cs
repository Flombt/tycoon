using System;
using System.Collections;
using System.IO;
using System.Reflection;
using MobileTycoon;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;
using MouseButton = UnityEngine.InputSystem.LowLevel.MouseButton;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

public sealed class StarterPlay
{
    [UnityTest]
    public IEnumerator PortraitSceneUsesItsHudAndCamera()
    {
        string id = "smoke-" + Guid.NewGuid().ToString("N");
        string path = Path.Combine(Application.persistentDataPath, "Tycoon", id);
        TextAsset isolated = null;
        Mouse mouse = null;
        Touchscreen touch = null;
        var definition = typeof(TycoonGame).GetField("definition", BindingFlags.Instance | BindingFlags.NonPublic);
        void Isolate(Scene scene, LoadSceneMode mode)
        {
            var game = Object.FindFirstObjectByType<TycoonGame>();
            if (!game) return;
            var original = (TextAsset)definition.GetValue(game);
            var site = SiteDefinition.Read(original.text);
            site.id = id;
            isolated = new TextAsset(JsonUtility.ToJson(site));
            definition.SetValue(game, isolated);
        }

        var background = InputSystem.settings.backgroundBehavior;
        var editor = InputSystem.settings.editorInputBehaviorInPlayMode;
        SceneManager.sceneLoaded += Isolate;
        try
        {
            if (Application.isBatchMode)
            {
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                InputSystem.settings.editorInputBehaviorInPlayMode =
                    InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            }
            yield return SceneManager.LoadSceneAsync("Starter", LoadSceneMode.Single);
            yield return null;
            var game = Object.FindFirstObjectByType<TycoonGame>();
            var lens = Object.FindFirstObjectByType<Camera>();
            var root = Object.FindFirstObjectByType<UIDocument>().rootVisualElement;
            Assert.That(game.Session.Site.id, Is.EqualTo(id));
            Assert.That(lens.orthographic, Is.True);
            Assert.That(root.Q<Label>("title").text, Is.EqualTo(game.Session.Site.title));

            // Record the down, movement and up in one input update.
            mouse = InputSystem.AddDevice<Mouse>();
            var center = new Vector2(Screen.width * .5f, Screen.height * .5f);
            var before = lens.transform.position;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = center }.WithButton(MouseButton.Left));
            InputSystem.QueueStateEvent(mouse, new MouseState { position = center + Vector2.right * 64 }.WithButton(MouseButton.Left));
            InputSystem.QueueStateEvent(mouse, new MouseState { position = center + Vector2.right * 64 });
            yield return null;
            yield return null;
            Assert.That(Vector3.Distance(before, lens.transform.position), Is.GreaterThan(.05f));
            Assert.That(root.Q("sheet").resolvedStyle.display, Is.EqualTo(DisplayStyle.None));

            touch = InputSystem.AddDevice<Touchscreen>();
            if (!touch.enabled) InputSystem.EnableDevice(touch);
            float beforePinch = lens.orthographicSize;
            Finger(touch, 1, center + Vector2.left * 24, TouchPhase.Began);
            Finger(touch, 2, center + Vector2.right * 24, TouchPhase.Began);
            if (Application.isBatchMode) InputSystem.Update();
            yield return null;
            Finger(touch, 1, center + Vector2.left * 48, TouchPhase.Moved);
            Finger(touch, 2, center + Vector2.right * 48, TouchPhase.Moved);
            if (Application.isBatchMode) InputSystem.Update();
            yield return null;
            yield return null;
            Assert.That(lens.orthographicSize, Is.LessThan(beforePinch));
            Finger(touch, 1, center + Vector2.left * 48, TouchPhase.Ended);
            Finger(touch, 2, center + Vector2.right * 48, TouchPhase.Ended);
            if (Application.isBatchMode) InputSystem.Update();
            yield return null;
            Assert.That(root.Q("sheet").resolvedStyle.display, Is.EqualTo(DisplayStyle.None));

            Submit(root.Q<Button>("facilities"));
            yield return null;
            var first = root.Q("catalogue").Q<Button>();
            Assert.That(first.text, Does.Contain(game.Session.Site.facilities[0].label));
            Submit(first);
            yield return new WaitForSecondsRealtime(.18f);
            Assert.That(root.Q<Label>("facility-name").text, Is.EqualTo(game.Session.Site.facilities[0].label));
            var offer = game.Session.Quote(0, UpgradeKind.Capacity);
            if (offer.Available)
            {
                long beforePurchase = game.Session.Balance;
                Submit(root.Q<Button>("upgrade-0"));
                Assert.That(game.Session.Building(0), Is.True);
                Assert.That(game.Session.Balance, Is.EqualTo(beforePurchase - offer.Cost));
            }
        }
        finally
        {
            SceneManager.sceneLoaded -= Isolate;
            if (mouse != null) InputSystem.RemoveDevice(mouse);
            if (touch != null) InputSystem.RemoveDevice(touch);
            InputSystem.settings.backgroundBehavior = background;
            InputSystem.settings.editorInputBehaviorInPlayMode = editor;
            var game = Object.FindFirstObjectByType<TycoonGame>();
            if (game) Object.DestroyImmediate(game.gameObject);
            if (isolated) Object.DestroyImmediate(isolated);
            if (Directory.Exists(path)) Directory.Delete(path, true);
        }
    }

    static void Finger(Touchscreen touchscreen, int id, Vector2 position, TouchPhase phase) =>
        InputSystem.QueueStateEvent(touchscreen, new TouchState { touchId = id, phase = phase, position = position, pressure = phase == TouchPhase.Ended ? 0 : 1 });

    static void Submit(Button button)
    {
        Assert.That(button, Is.Not.Null);
        using var e = NavigationSubmitEvent.GetPooled();
        e.target = button;
        button.SendEvent(e);
    }
}
