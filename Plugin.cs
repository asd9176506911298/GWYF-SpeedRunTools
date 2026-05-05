using BepInEx;
using BepInEx.Logging;
using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;
using HarmonyLib.Tools;

namespace GambleWithYourFriendsSpeedRunTools
{
    [BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
    public class Plugin : BaseUnityPlugin
    {
        internal static new ManualLogSource Logger;

        private void Awake()
        {
            Logger = base.Logger;
            Logger.LogInfo($"Plugin {MyPluginInfo.PLUGIN_GUID} is loaded!");

            // 掛上 Visualizer
            var go = new GameObject("TriggerVisualizer");
            DontDestroyOnLoad(go);
            go.AddComponent<TriggerVisualizer>();
        }
    }

    public class TriggerVisualizer : MonoBehaviour
    {
        private List<LineRenderer> _lines = new List<LineRenderer>();
        private bool _enabled = false;

        void Update()
        {
            if (Keyboard.current != null && Keyboard.current.f1Key.wasPressedThisFrame)
            {
                _enabled = !_enabled;
                Plugin.Logger.LogInfo("Toggled Trigger Visualizer: " + _enabled);
            }

            ClearLines();

            if (!_enabled) return;

            // 抓取場景中所有的 3D 碰撞體
            foreach (var col in FindObjectsOfType<Collider>())
            {
                Color color = col.isTrigger ? Color.red : Color.green;
                DrawBox3D(col.bounds, color);
            }
        }

        void ClearLines()
        {
            foreach (var lr in _lines)
                if (lr != null) Destroy(lr.gameObject);
            _lines.Clear();
        }

        void DrawBox3D(Bounds b, Color color)
        {
            var child = new GameObject("_viz");
            var lr = child.AddComponent<LineRenderer>();

            // 為了畫出一個完整立方體且不重複拉線，我們需要 16 個點位
            lr.positionCount = 16;
            lr.startWidth = 0.02f;
            lr.endWidth = 0.02f;
            lr.material = new Material(Shader.Find("Sprites/Default"));
            lr.startColor = color;
            lr.endColor = color;
            lr.useWorldSpace = true;

            // 定義 8 個頂點
            Vector3 v3FrontTopLeft = new Vector3(b.min.x, b.max.y, b.min.z);
            Vector3 v3FrontTopRight = new Vector3(b.max.x, b.max.y, b.min.z);
            Vector3 v3FrontBottomLeft = new Vector3(b.min.x, b.min.y, b.min.z);
            Vector3 v3FrontBottomRight = new Vector3(b.max.x, b.min.y, b.min.z);
            Vector3 v3BackTopLeft = new Vector3(b.min.x, b.max.y, b.max.z);
            Vector3 v3BackTopRight = new Vector3(b.max.x, b.max.y, b.max.z);
            Vector3 v3BackBottomLeft = new Vector3(b.min.x, b.min.y, b.max.z);
            Vector3 v3BackBottomRight = new Vector3(b.max.x, b.min.y, b.max.z);

            // 畫線順序 (一筆畫出 3D 框)
            lr.SetPosition(0, v3FrontTopLeft);
            lr.SetPosition(1, v3FrontTopRight);
            lr.SetPosition(2, v3FrontBottomRight);
            lr.SetPosition(3, v3FrontBottomLeft);
            lr.SetPosition(4, v3FrontTopLeft);
            lr.SetPosition(5, v3BackTopLeft);
            lr.SetPosition(6, v3BackTopRight);
            lr.SetPosition(7, v3BackBottomRight);
            lr.SetPosition(8, v3BackBottomLeft);
            lr.SetPosition(9, v3BackTopLeft);
            lr.SetPosition(10, v3BackTopRight);
            lr.SetPosition(11, v3FrontTopRight);
            lr.SetPosition(12, v3FrontBottomRight);
            lr.SetPosition(13, v3BackBottomRight);
            lr.SetPosition(14, v3BackBottomLeft);
            lr.SetPosition(15, v3FrontBottomLeft);

            _lines.Add(lr);
        }
    }
}