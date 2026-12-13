#if USE_GAME_STUBS
using System;

namespace ICities
{
    public interface IUserMod
    {
        string Name { get; }
        string Description { get; }
    }

    public enum LoadMode
    {
        NewGame = 0,
        LoadGame = 1,
        NewGameFromScenario = 2
    }

    public abstract class LoadingExtensionBase
    {
        public virtual void OnLevelLoaded(LoadMode mode) { }
        public virtual void OnLevelUnloading() { }
    }
}

namespace UnityEngine
{
    public class Object { }

    public class Component : Object
    {
        public T AddComponent<T>() where T : Component, new() { return new T(); }
    }

    public class MonoBehaviour : Component { }

    public struct Vector2
    {
        public float x;
        public float y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
    }

    public struct Vector3
    {
        public float x;
        public float y;
        public float z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
    }

    public static class Debug
    {
        public static void Log(object message) { }
        public static void LogWarning(object message) { }
        public static void LogError(object message) { }
    }
}

namespace ColossalFramework
{
    public class SavedFloat
    {
        public float value { get; set; }
        public SavedFloat(string name, string fileName, float def, bool autoUpdate) { value = def; }
    }
}

namespace ColossalFramework.UI
{
    public delegate void MouseEventHandler(UIComponent component, object eventParam);

    public class UIComponent
    {
        public string name { get; set; }
        public UnityEngine.Vector2 size { get; set; }
        public UnityEngine.Vector3 relativePosition { get; set; }
        public float scale { get; set; }
        public bool isVisible { get; set; }
        public event MouseEventHandler eventClick;

        public T AddUIComponent<T>() where T : UIComponent, new() { return new T(); }
        public UIComponent Find(string name) { return null; }
        public void InvokeClickForTest()
        {
            if (eventClick != null) eventClick(this, null);
        }
    }

    public class UIPanel : UIComponent { }

    public class UILabel : UIComponent
    {
        public string text { get; set; }
    }

    public class UIButton : UIComponent
    {
        public string text { get; set; }
    }

    public class UIView : UIComponent
    {
        public static UIView GetAView() { return new UIView(); }
    }
}
#endif
