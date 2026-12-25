using Hidden.Core;
using UnityEngine;
using Pose = Hidden.Core.Pose;

namespace Hidden.Game
{
    // One watcher's drawn zones: the focus, and the periphery as two wings either side of it when it has one.
    internal sealed class SightView
    {
        readonly ConeView focus;
        readonly ConeView leftWing;
        readonly ConeView rightWing;

        SightView(ConeView focus, ConeView leftWing, ConeView rightWing)
        {
            this.focus = focus;
            this.leftWing = leftWing;
            this.rightWing = rightWing;
        }

        // The zones meet edge to edge instead of overlapping, because green over orange blends to mud.
        public static SightView Create(Transform parent, string who, int index, GridMap map, ViewField field, Smoke smoke, ViewConfig view, Material cone)
        {
            ConeView focus = NewCone(parent, who + "Cone" + index, map, field.Focus, SortOrder.Cone, 0f, smoke, view, cone);
            if (!field.HasPeripheral) return new SightView(focus, null, null);
            float halfWing = (field.Peripheral.HalfAngle - field.Focus.HalfAngle) / 2f;
            float turn = field.Focus.HalfAngle + halfWing;
            var wing = new ViewCone(halfWing, field.Peripheral.Range);
            return new SightView(focus,
                NewCone(parent, who + "LeftWing" + index, map, wing, SortOrder.Periphery, turn, smoke, view, cone),
                NewCone(parent, who + "RightWing" + index, map, wing, SortOrder.Periphery, -turn, smoke, view, cone));
        }

        static ConeView NewCone(Transform parent, string name, GridMap map, ViewCone cone, int order, float turn, Smoke smoke, ViewConfig view, Material material)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            var coneView = go.AddComponent<ConeView>();
            coneView.Setup(map, cone, view.raysPerCone, material, order, turn, smoke);
            return coneView;
        }

        // A watcher who sees nothing shows no zones.
        public void Hide()
        {
            focus.Hide();
            if (leftWing == null) return;
            leftWing.Hide();
            rightWing.Hide();
        }

        public void Draw(Pose pose, bool alarmed, ViewConfig view)
        {
            focus.Draw(pose, WithAlpha(alarmed ? view.alert : view.focusZone, view.coneAlpha));
            if (leftWing == null) return;
            Color wing = WithAlpha(alarmed ? view.alert : view.peripheryZone, view.peripheryAlpha);
            leftWing.Draw(pose, wing);
            rightWing.Draw(pose, wing);
        }

        static Color WithAlpha(Color c, float alpha) => new Color(c.r, c.g, c.b, alpha);
    }
}
