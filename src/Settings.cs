using Windows.Storage;
using Windows.System;

namespace ReticleWidget
{
    /// <summary>Sparar val mellan körningar.</summary>
    static class Settings
    {
        static readonly ApplicationDataContainer Store = ApplicationData.Current.LocalSettings;

        static int Get(string key, int initial) => Store.Values.TryGetValue(key, out object v) ? (int)v : initial;

        public static ReticleStyle LoadStyle()
        {
            var d = new ReticleStyle();
            return new ReticleStyle
            {
                Shape = (Shape)Get("shape", (int)d.Shape), Color = Get("color", d.Color), Size = Get("size", d.Size),
                Thickness = Get("thickness", d.Thickness), Gap = Get("gap", d.Gap),
                Outline = Get("outline", d.Outline), Opacity = Get("opacity", d.Opacity)
            };
        }

        public static void SaveStyle(ReticleStyle s)
        {
            Store.Values["shape"] = (int)s.Shape; Store.Values["color"] = s.Color; Store.Values["size"] = s.Size;
            Store.Values["thickness"] = s.Thickness; Store.Values["gap"] = s.Gap;
            Store.Values["outline"] = s.Outline; Store.Values["opacity"] = s.Opacity;
        }

        public static VirtualKey ToggleKey
        {
            get => (VirtualKey)Get("toggleKey", (int)VirtualKey.Insert);
            set => Store.Values["toggleKey"] = (int)value;
        }
    }
}
