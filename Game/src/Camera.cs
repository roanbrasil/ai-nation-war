using Godot;
namespace Cinzas;
public partial class CameraRts : Camera3D
{
    public Vector2 Alvo; public float Zoom = 34, Yaw, Longe = 80; float z = 34, y; Vector2 a; public Vector2 Limite; public bool Borda = true, Livre = true; float tremor;
    public override void _Ready() { Fov = 28; Near = .5f; Far = 640; Pular(); }
    public void Pular() { a = Alvo; z = Zoom; y = Yaw; Aplicar(); }
    public void Tremer(Vector3 p, float f) { float d = new Vector2(p.X, p.Z).DistanceTo(a); tremor = Mathf.Max(tremor, f * Mathf.Clamp(1 - d / 45, 0, 1)); }
    public override void _Process(double dd)
    {
        float dt = (float)dd; var m = Vector2.Zero; if (Livre)
        {
            if (Input.IsKeyPressed(Key.Up)) m.Y--; if (Input.IsKeyPressed(Key.Down)) m.Y++; if (Input.IsKeyPressed(Key.Left)) m.X--; if (Input.IsKeyPressed(Key.Right)) m.X++;
            var w = GetWindow(); if (Borda && w.HasFocus()) { var p = GetViewport().GetMousePosition(); var s = GetViewport().GetVisibleRect().Size; if (p.X <= 3) m.X--; if (p.X >= s.X - 4) m.X++; if (p.Y <= 3) m.Y--; if (p.Y >= s.Y - 4) m.Y++; }
            if (Input.IsKeyPressed(Key.Pageup)) Yaw += dt * 1.6f; if (Input.IsKeyPressed(Key.Pagedown)) Yaw -= dt * 1.6f;
        }
        if (m != Vector2.Zero) Alvo += m.LimitLength().Rotated(-y) * dt * Zoom * 1.15f; Alvo = Alvo.Clamp(new(4, 2), Limite - new Vector2(4, 0)); float k = 1 - Mathf.Exp(-dt * 11); a = a.Lerp(Alvo, k); z = Mathf.Lerp(z, Zoom, k); y = Mathf.Lerp(y, Yaw, k); tremor *= Mathf.Exp(-dt * 6); Aplicar();
    }
    public void Arrastar(Vector2 px) => Alvo -= px.Rotated(-y) * Zoom * .0011f;
    void Aplicar() { float t = Mathf.InverseLerp(14, 80, z), inc = Mathf.DegToRad(Mathf.Lerp(40, 58, Mathf.Sqrt(Mathf.Clamp(t, 0, 1))) + 12 * Mathf.Clamp((z - 80) / 200, 0, 1)); var dir = new Vector3(0, Mathf.Sin(inc), Mathf.Cos(inc)).Rotated(Vector3.Up, y); var foco = new Vector3(a.X, 1, a.Y); Position = foco + dir * z * 1.46f + new Vector3(GD.Randf() - .5f, GD.Randf() - .5f, GD.Randf() - .5f) * tremor; Basis = Basis.LookingAt(-dir, Vector3.Up); }
}
