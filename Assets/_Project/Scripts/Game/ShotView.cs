using UnityEngine;

namespace Hidden.Game
{
    // One gun's shot: a flash at the muzzle and a streak to the target, both gone within a few frames.
    public sealed class ShotView
    {
        readonly SpriteRenderer flash;
        readonly SpriteRenderer tracer;
        readonly ViewConfig view;
        readonly AnimConfig anim;
        float seconds;

        public bool Fired { get; private set; }

        public ShotView(Transform parent, Sprite disc, Material material, ViewConfig view, string prefix = "")
        {
            this.view = view;
            anim = view.anim;
            tracer = ViewUtil.Quad(parent, prefix + "Tracer", disc, material, view.gunFlash, Vector2.zero, Vector2.zero, SortOrder.Shot);
            flash = ViewUtil.Quad(parent, prefix + "Flash", disc, material, view.gunFlash, Vector2.zero, Vector2.zero, SortOrder.Shot);
            tracer.enabled = false;
            flash.enabled = false;
        }

        public void Fire(Vector2 muzzle, Vector2 target)
        {
            Fired = true;
            seconds = 0f;
            Vector2 path = target - muzzle;
            flash.transform.position = new Vector3(muzzle.x, muzzle.y, 0f);
            Transform t = tracer.transform;
            Vector2 middle = (muzzle + target) * 0.5f;
            t.position = new Vector3(middle.x, middle.y, 0f);
            t.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(path.y, path.x) * Mathf.Rad2Deg);
            t.localScale = new Vector3(path.magnitude, anim.tracerWidth, 1f);
            Show();
        }

        public void Tick(float dt)
        {
            if (!Fired) return;
            seconds += dt;
            Show();
        }

        void Show()
        {
            float f = 1f - seconds / anim.flashSeconds;
            flash.enabled = f > 0f;
            float size = anim.flashDiameter * Mathf.Max(0f, f);
            flash.transform.localScale = new Vector3(size, size, 1f);

            Color c = view.gunFlash;
            c.a = Mathf.Max(0f, 1f - seconds / anim.tracerSeconds);
            tracer.enabled = c.a > 0f;
            tracer.color = c;
        }
    }
}
