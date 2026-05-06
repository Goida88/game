using UnityEngine;

namespace RiftHunter.UI
{
    /// <summary>
    /// Unity 2022.3+: встроенный Arial.ttf недоступен, рекомендуется LegacyRuntime.ttf.
    /// </summary>
    public static class RuntimeUiFonts
    {
        private static Font cached;

        public static Font DefaultUIFont()
        {
            if (cached != null)
            {
                return cached;
            }

            foreach (string path in new[] { "LegacyRuntime.ttf", "Arial.ttf" })
            {
                try
                {
                    Font loaded = Resources.GetBuiltinResource<Font>(path);
                    if (loaded != null)
                    {
                        cached = loaded;
                        return cached;
                    }
                }
                catch (System.ArgumentException)
                {
                    // Arial и др. могут быть явно запрещены в этой версии редактора.
                }
            }

            cached = Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI", "Arial", "Helvetica" }, 16);
            return cached;
        }
    }
}
