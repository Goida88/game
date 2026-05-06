using UnityEngine;

namespace RiftHunter.UI
{
    /// <summary>
    /// Экран поражения в мировых координатах камеры; работает при timeScale = 0.
    /// </summary>
    public sealed class GameOverPresenter : MonoBehaviour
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

            Transform existing = cam.transform.Find("GameOverHud_World");
            if (existing != null)
            {
                Destroy(existing.gameObject);
            }

            GameObject root = new GameObject("GameOverHud_World");
            root.transform.SetParent(cam.transform, false);

            GameOverPresenter presenter = root.AddComponent<GameOverPresenter>();
            presenter.BuildUi(root.transform);
        }

        private void BuildUi(Transform hudRoot)
        {
            titleTransform = CreateLabel(
                hudRoot,
                "GameOverTitle",
                "ПОРАЖЕНИЕ",
                72,
                new Vector3(0f, 0.14f, 0.94f),
                new Color(1f, 0.35f, 0.38f));

            CreateLabel(
                hudRoot,
                "GameOverSubtitle",
                "Здоровье закончилось.",
                34,
                new Vector3(0f, -0.02f, 0.94f),
                new Color(0.94f, 0.88f, 0.88f));

            CreateLabel(
                hudRoot,
                "GameOverHint",
                "Арена не удержана. Игра на паузе.",
                24,
                new Vector3(0f, -0.12f, 0.94f),
                new Color(0.62f, 0.52f, 0.55f));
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

            float pulse = 1f + 0.06f * Mathf.Sin(Time.unscaledTime * 2.2f);
            titleTransform.localScale = new Vector3(pulse, pulse, 1f);
        }
    }
}
