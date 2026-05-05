using BepInEx;
using BepInEx.Logging;
using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

namespace GambleWithYourFriendsSpeedRunTools
{
    [BepInPlugin("com.yourname.speedruntools", "SpeedRunTools", "1.0.0")]
    public class Plugin : BaseUnityPlugin
    {
        internal static new ManualLogSource Logger;
        private void Awake()
        {
            Logger = base.Logger;
            var go = new GameObject("TriggerVisualizer");
            DontDestroyOnLoad(go);
            go.AddComponent<TriggerVisualizer>();
        }
    }

    public class TriggerVisualizer : MonoBehaviour
    {
        private List<GameObject> _lineObjects = new List<GameObject>();
        private bool _enabled = false;
        private Material _lineMaterial;

        private GameObject _playerObj;
        private CapsuleCollider _playerCollider;

        void Awake()
        {
            _lineMaterial = new Material(Shader.Find("Sprites/Default"));
        }

        void Update()
        {
            if (Keyboard.current != null && Keyboard.current.f1Key.wasPressedThisFrame)
            {
                _enabled = !_enabled;
                Plugin.Logger.LogInfo("Toggled Trigger Visualizer: " + _enabled);
            }

            if (Keyboard.current != null && Keyboard.current.f12Key.wasPressedThisFrame)
            {
                InputEvents.IsDev = !InputEvents.IsDev;
                Plugin.Logger.LogInfo("Toggled Dev Feature: " + InputEvents.IsDev);
            }

            ClearLines();
            if (!_enabled) return;

            FindPlayer();

            // 1. 畫玩家 (膠囊體)
            if (_playerObj != null && _playerCollider != null)
            {
                // 畫出真正的膠囊形狀 (青藍色)
                DrawCapsule3D(_playerCollider, Color.cyan);
                // 畫出判定點 (白色十字)
                DrawCross3D(_playerObj.transform.position, 0.2f, Color.white);
            }

            // 2. 畫場景中的碰撞體
            foreach (var col in FindObjectsOfType<Collider>())
            {
                if (_playerCollider != null && col == _playerCollider) continue;
                if (!col.enabled) continue;

                Color color = col.isTrigger ? Color.red : Color.green;

                if (_playerObj != null)
                {
                    Vector3 playerPos = _playerObj.transform.position;
                    // 遊戲邏輯判定是用 Bounds (方框)
                    if (col.bounds.Contains(playerPos)) color = Color.yellow;
                    else if (col.bounds.Intersects(_playerCollider.bounds)) color = new Color(1f, 0.5f, 0f);
                }

                // 如果是 Trigger 且你想看判定區，畫方框
                // 如果你想看實際物理形狀，可以判斷類型畫 Capsule 或 Box
                if (col is CapsuleCollider capsule && !col.isTrigger)
                    DrawCapsule3D(capsule, color);
                else
                    DrawBox3D(col.bounds, color);
            }
        }

        void FindPlayer()
        {
            if (_playerObj == null)
            {
                _playerObj = GameObject.Find("Player(Clone)/Model/Body");
                if (_playerObj != null) _playerCollider = _playerObj.GetComponent<CapsuleCollider>();
            }
        }

        void ClearLines()
        {
            foreach (var obj in _lineObjects) if (obj != null) Destroy(obj);
            _lineObjects.Clear();
        }

        // 繪製膠囊體的方法
        void DrawCapsule3D(CapsuleCollider cap, Color color)
        {
            float radius = cap.radius;
            float height = cap.height;
            Vector3 center = cap.center;
            Transform tr = cap.transform;

            // 計算世界座標中的上下球心
            // Capsule 方向: 0=X, 1=Y, 2=Z (通常是 1)
            Vector3 dir = Vector3.up;
            if (cap.direction == 0) dir = Vector3.right;
            else if (cap.direction == 2) dir = Vector3.forward;

            float offset = Mathf.Max(0, (height / 2) - radius);
            Vector3 bottomLocal = center - dir * offset;
            Vector3 topLocal = center + dir * offset;

            Vector3 bottomWorld = tr.TransformPoint(bottomLocal);
            Vector3 topWorld = tr.TransformPoint(topLocal);

            // 畫上下兩個圓圈
            DrawCircle(bottomWorld, radius, tr.rotation, color);
            DrawCircle(topWorld, radius, tr.rotation, color);

            // 畫四條連接線 (側邊)
            // 這裡簡單取物體的旋轉向量來偏移
            Vector3 side1 = tr.right * radius;
            Vector3 side2 = -tr.right * radius;
            Vector3 side3 = tr.forward * radius;
            Vector3 side4 = -tr.forward * radius;

            DrawLine(bottomWorld + side1, topWorld + side1, color);
            DrawLine(bottomWorld + side2, topWorld + side2, color);
            DrawLine(bottomWorld + side3, topWorld + side3, color);
            DrawLine(bottomWorld + side4, topWorld + side4, color);
        }

        void DrawCircle(Vector3 center, float radius, Quaternion rotation, Color color)
        {
            var child = new GameObject("_circle");
            _lineObjects.Add(child);
            var lr = child.AddComponent<LineRenderer>();
            int segments = 20;
            lr.positionCount = segments + 1;
            lr.startWidth = lr.endWidth = 0.02f;
            lr.material = _lineMaterial;
            lr.startColor = lr.endColor = color;
            lr.useWorldSpace = true;

            for (int i = 0; i <= segments; i++)
            {
                float angle = i * Mathf.PI * 2 / segments;
                // 在局部空間建立圓圈然後旋轉
                Vector3 pos = new Vector3(Mathf.Cos(angle) * radius, 0, Mathf.Sin(angle) * radius);
                lr.SetPosition(i, center + (rotation * pos));
            }
        }

        void DrawLine(Vector3 start, Vector3 end, Color color)
        {
            var child = new GameObject("_line");
            _lineObjects.Add(child);
            var lr = child.AddComponent<LineRenderer>();
            lr.positionCount = 2;
            lr.startWidth = lr.endWidth = 0.02f;
            lr.material = _lineMaterial;
            lr.startColor = lr.endColor = color;
            lr.useWorldSpace = true;
            lr.SetPosition(0, start);
            lr.SetPosition(1, end);
        }

        void DrawCross3D(Vector3 pos, float size, Color color)
        {
            DrawLine(pos + Vector3.left * size, pos + Vector3.right * size, color);
            DrawLine(pos + Vector3.up * size, pos + Vector3.down * size, color);
            DrawLine(pos + Vector3.forward * size, pos + Vector3.back * size, color);
        }

        void DrawBox3D(Bounds b, Color color)
        {
            var child = new GameObject("_box");
            _lineObjects.Add(child);
            var lr = child.AddComponent<LineRenderer>();
            lr.positionCount = 16;
            lr.startWidth = lr.endWidth = 0.02f;
            lr.material = _lineMaterial;
            lr.startColor = lr.endColor = color;
            lr.useWorldSpace = true;

            Vector3 min = b.min; Vector3 max = b.max;
            Vector3[] pts = new Vector3[8];
            pts[0] = new Vector3(min.x, max.y, min.z); pts[1] = new Vector3(max.x, max.y, min.z);
            pts[2] = new Vector3(min.x, min.y, min.z); pts[3] = new Vector3(max.x, min.y, min.z);
            pts[4] = new Vector3(min.x, max.y, max.z); pts[5] = new Vector3(max.x, max.y, max.z);
            pts[6] = new Vector3(min.x, min.y, max.z); pts[7] = new Vector3(max.x, min.y, max.z);

            lr.SetPosition(0, pts[0]); lr.SetPosition(1, pts[1]); lr.SetPosition(2, pts[3]);
            lr.SetPosition(3, pts[2]); lr.SetPosition(4, pts[0]); lr.SetPosition(5, pts[4]);
            lr.SetPosition(6, pts[5]); lr.SetPosition(7, pts[7]); lr.SetPosition(8, pts[6]);
            lr.SetPosition(9, pts[4]); lr.SetPosition(10, pts[5]); lr.SetPosition(11, pts[1]);
            lr.SetPosition(12, pts[3]); lr.SetPosition(13, pts[7]); lr.SetPosition(14, pts[6]);
            lr.SetPosition(15, pts[2]);
        }
    }
}