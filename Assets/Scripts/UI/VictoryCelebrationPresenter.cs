using UnityEngine;

namespace RiftHunter.UI
{
    /// <summary>
    /// Заставка победы в координатах камеры; работает при timeScale = 0 (пульсация через unscaledTime).
    /// </summary>
    public sealed class VictoryCelebrationPresenter : MonoBehaviour
    {
        private Transform titleTransform;

        public static void Show()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                foreach (Camera candidate in Object.FindObjectsOfType<Camera>())
                {
                    if (candidate.CompareTag("MainCamera"))
                    {
                        cam = candidate;
                        break;
                    }
                }
            }

            if (cam == null)
            {
                return;
            }

            Transform existing = cam.transform.Find("VictoryHud_World");
            if (existing != null)
            {
                Destroy(existing.gameObject);
            }

            GameObject root = new GameObject("VictoryHud_World");
            root.transform.SetParent(cam.transform, false);

            VictoryCelebrationPresenter presenter = root.AddComponent<VictoryCelebrationPresenter>();
            presenter.BuildUi(root.transform);
        }

        private void BuildUi(Transform hudRoot)
        {
            titleTransform = CreateLabel(
                hudRoot,
                "VictoryTitle",
                "ПОБЕДА!",
                72,
                new Vector3(0f, 0.14f, 0.94f),
                new Color(0.12f, 0.98f, 1f));

            CreateLabel(
                hudRoot,
                "VictorySubtitle",
                "Все нестабильные разломы закрыты.",
                34,
                new Vector3(0f, -0.02f, 0.94f),
                new Color(0.93f, 0.95f, 1f));

            CreateLabel(
                hudRoot,
                "VictoryHint",
                "Арена стабилизирована. Игра на паузе.",
                24,
                new Vector3(0f, -0.12f, 0.94f),
                new Color(0.55f, 0.6f, 0.78f));
        }

        private static Transform CreateLabel(
            Transform parent,
            string objectName,
            string text,
            int fontSize,
            Vector3 localPosition,
            Color color)
        {
            GameObject go = new GameObject(objectName);
            go.transform.SetParent(parent, false);
            go.transform.localRotation = Quaternion.identity;
            go.transform.localPosition = localPosition;

            TextMesh mesh = go.AddComponent<TextMesh>();
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.fontSize = fontSize;
            mesh.characterSize = 0.016f;
            mesh.color = color;
            mesh.text = text;
            mesh.fontStyle = FontStyle.Bold;

            Font f = RuntimeUiFonts.DefaultUIFont();
            if (f != null)
            {
                mesh.font = f;
            }

            return go.transform;
        }

        private void Update()
        {
            if (titleTransform == null)
            {
                return;
            }

            float pulse = 1f + 0.08f * Mathf.Sin(Time.unscaledTime * 2.75f);
            titleTransform.localScale = new Vector3(pulse, pulse, 1f);
        }
    }
}
