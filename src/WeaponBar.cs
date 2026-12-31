// The key of each weapon you have, next to the "Leave early" hint. The one in use is lit.
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace PermanentUpgrades
{
    internal class WeaponBar : HudRow
    {
        private const float IconSize = 52f, Space = 14f;
        private List<KeyValuePair<KeyCode, TurretDescription>> weapons = new List<KeyValuePair<KeyCode, TurretDescription>>();
        private readonly Dictionary<TurretDescription, Image> icons = new Dictionary<TurretDescription, Image>();

        internal WeaponBar(Transform canvas) : base(canvas, new Vector2(0.46f, 0.0375f)) { }

        internal void Show(List<KeyValuePair<KeyCode, TurretDescription>> now, TurretDescription current, bool active)
        {
            if (!now.SequenceEqual(weapons)) Again();
            weapons = now;
            Show(active);
            if (Visible) foreach (KeyValuePair<TurretDescription, Image> i in icons) i.Value.color = new Color(1f, 1f, 1f, i.Key == current ? 1f : 0.5f);
        }

        protected override void Fill()
        {
            icons.Clear();
            float x = 0f;
            foreach (KeyValuePair<KeyCode, TurretDescription> w in weapons)
            {
                Sprite key = KeyIcon(w.Key);
                if (key) x = Add("Key " + w.Key, key, x, KeyHeight * key.rect.width / key.rect.height, KeyHeight).rectTransform.offsetMax.x + Gap;
                Image icon = Add(w.Value.name, w.Value.Icon, x, IconSize, IconSize);
                icons[w.Value] = icon;
                x += IconSize + Space;
            }
        }
    }
}
